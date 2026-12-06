using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;


namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

// Shorthand for the real matrix type used throughout this file.
using RealMatrix = Matrix<double>;
// Shorthand for the real vector type used throughout this file.
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// A quadratic space whose metric matrix M has p positive and q negative directions, laid out in Witt form.
/// The first min(p, q) null pairs occupy coordinates (2k, 2k + 1) (zero-based) and each carries the block [[0, 1], [1, 0]], so every pair is null (isotropic).
/// The remaining |p − q| coordinates form a tail of diagonal entries, all equal to +1 when p ≥ q and all equal to −1 otherwise.
/// M is symmetric and M⁻¹ = M, so MetricMatrix and MetricMatrixInverse are the same matrix.
/// Each null pair has signature (1, 1), so the form is equivalent to diag(+1 × p, −1 × q). The orthogonal Hadamard-type matrix returned by GetHadamardMatrix converts between this layout and the canonical diagonal layout.
/// Factorisations, exponentials, logarithms and exp-image tests are delegated to the canonical space obtained from ToMetricSpace, while inner products and metric products are evaluated directly on the Witt layout.
/// </summary>
public sealed class WittQuadraticSpace :
    QuadraticSpace<WittQuadraticSpace, WittSubspace, WittBivector, WittSimilitude>
{

    /// <summary>
    /// The correctly rounded constant 1/√2 used by every Witt ↔ canonical conversion in this class.
    /// </summary>
    private const double InvSqrt2 = 0.70710678118654752440;

    /// <summary>
    /// Creates a positive-definite space of the given dimension, Witt(dimensions, 0), whose metric is the identity. Tolerances are derived from the dimension.
    /// </summary>
    /// <param name="dimensions">The number of positive directions, which is also the total dimension.</param>
    /// <returns>A new Witt space with no null pairs.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Euclidean(int dimensions)
        => new WittQuadraticSpace(dimensions, 0, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));

    /// <summary>
    /// Creates a positive-definite space of the given dimension, Witt(dimensions, 0), using a custom zero tolerance.
    /// </summary>
    /// <param name="dimensions">The number of positive directions, which is also the total dimension.</param>
    /// <param name="zeroTolerance">The threshold below which a value is treated as zero.</param>
    /// <returns>A new Witt space with no null pairs.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Euclidean(int dimensions, double zeroTolerance)
        => new WittQuadraticSpace(dimensions, 0, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));

    /// <summary>
    /// Creates a positive-definite space of the given dimension, Witt(dimensions, 0), using the supplied tolerances with their dimension set to dimensions.
    /// </summary>
    /// <param name="dimensions">The number of positive directions, which is also the total dimension.</param>
    /// <param name="tolerances">The numerical tolerances to use. Their dimension setting is replaced by dimensions.</param>
    /// <returns>A new Witt space with no null pairs.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Euclidean(int dimensions, NumericalLinearAlgebraTolerances tolerances)
        => new WittQuadraticSpace(dimensions, 0, tolerances.SetDimensions(dimensions));

    /// <summary>
    /// Creates a Minkowski-type space of the given dimension, Witt(dimensions − 1, 1), with one negative direction. Tolerances are derived from the dimension.
    /// For dimensions of at least 2 the space has one null pair, so its layout is the Witt layout and not the diagonal form diag(+1, …, +1, −1).
    /// </summary>
    /// <param name="dimensions">The total dimension of the space.</param>
    /// <returns>A new Witt space with one negative direction.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Minkowski(int dimensions)
        => new WittQuadraticSpace(dimensions - 1, 1, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));

    /// <summary>
    /// Creates a Minkowski-type space of the given dimension, Witt(dimensions − 1, 1), using a custom zero tolerance.
    /// </summary>
    /// <param name="dimensions">The total dimension of the space.</param>
    /// <param name="zeroTolerance">The threshold below which a value is treated as zero.</param>
    /// <returns>A new Witt space with one negative direction.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Minkowski(int dimensions, double zeroTolerance)
        => new WittQuadraticSpace(dimensions - 1, 1, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));

    /// <summary>
    /// Creates a Minkowski-type space of the given dimension, Witt(dimensions − 1, 1), using the supplied tolerances with their dimension set to dimensions.
    /// </summary>
    /// <param name="dimensions">The total dimension of the space.</param>
    /// <param name="tolerances">The numerical tolerances to use. Their dimension setting is replaced by dimensions.</param>
    /// <returns>A new Witt space with one negative direction.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Minkowski(int dimensions, NumericalLinearAlgebraTolerances tolerances)
        => new WittQuadraticSpace(dimensions - 1, 1, tolerances.SetDimensions(dimensions));

    /// <summary>
    /// Creates a Witt space with the given numbers of positive and negative directions, using tolerances derived from the total dimension.
    /// </summary>
    /// <param name="positiveDimensions">The number p of positive directions.</param>
    /// <param name="negativeDimensions">The number q of negative directions.</param>
    /// <returns>A new Witt space with min(p, q) null pairs and a tail of |p − q| entries.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Witt(int positiveDimensions, int negativeDimensions)
        => new WittQuadraticSpace(positiveDimensions, negativeDimensions, NumericalLinearAlgebraTolerances.FromDimensions(positiveDimensions + negativeDimensions));

    /// <summary>
    /// Creates a Witt space with the given numbers of positive and negative directions, using a custom zero tolerance.
    /// </summary>
    /// <param name="positiveDimensions">The number p of positive directions.</param>
    /// <param name="negativeDimensions">The number q of negative directions.</param>
    /// <param name="zeroTolerance">The threshold below which a value is treated as zero.</param>
    /// <returns>A new Witt space with min(p, q) null pairs and a tail of |p − q| entries.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Witt(int positiveDimensions, int negativeDimensions, double zeroTolerance)
        => new WittQuadraticSpace(positiveDimensions, negativeDimensions, NumericalLinearAlgebraTolerances.FromDimensions(positiveDimensions + negativeDimensions, zeroTolerance));

    /// <summary>
    /// Creates a Witt space with the given numbers of positive and negative directions, using the supplied tolerances with their dimension set to p + q.
    /// </summary>
    /// <param name="positiveDimensions">The number p of positive directions.</param>
    /// <param name="negativeDimensions">The number q of negative directions.</param>
    /// <param name="tolerances">The numerical tolerances to use. Their dimension setting is replaced by p + q.</param>
    /// <returns>A new Witt space with min(p, q) null pairs and a tail of |p − q| entries.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WittQuadraticSpace Witt(int positiveDimensions, int negativeDimensions, NumericalLinearAlgebraTolerances tolerances)
        => new WittQuadraticSpace(positiveDimensions, negativeDimensions, tolerances.SetDimensions(positiveDimensions + negativeDimensions));

    /// <summary>
    /// Cached Hadamard-type matrix H returned by GetHadamardMatrix, or null until it is first built.
    /// </summary>
    private RealMatrix? _hadamardMatrix;

    /// <summary>
    /// Cached inverse of H, which is Hᵀ, returned by GetHadamardMatrixInverse, or null until it is first built.
    /// </summary>
    private RealMatrix? _hadamardMatrixInverse;

    /// <summary>
    /// The canonical space with the same signature (p, q, 0). It is created on first use and then reused.
    /// </summary>
    internal CanonicalQuadraticSpace CanonicalSpace => field ??= ToCanonicalSpace();

    /// <summary>
    /// The metric matrix M in Witt layout, a sparse symmetric n × n matrix.
    /// </summary>
    protected internal override RealMatrix MetricMatrix { get; }

    /// <summary>
    /// The inverse of the metric matrix. Since M² = I, this is the same matrix as MetricMatrix.
    /// </summary>
    protected internal override RealMatrix MetricMatrixInverse { get; }

    /// <summary>
    /// The metric-matrix kind of this space, which is always the Witt kind.
    /// </summary>
    public override QuadraticSpaceMetricMatrixKind MetricMatrixKind => QuadraticSpaceMetricMatrixKind.Witt;

    /// <summary>
    /// True when the space has no negative directions (q = 0), so the metric is positive definite.
    /// </summary>
    public override bool IsPositiveDefinite => NegativeDimensions == 0;

    /// <summary>
    /// True when the space has no positive directions (p = 0), so the metric is negative definite.
    /// </summary>
    public override bool IsNegativeDefinite => PositiveDimensions == 0;

    /// <summary>
    /// True when the metric is definite, that is, when either p = 0 or q = 0.
    /// </summary>
    public override bool IsDefinite => NegativeDimensions == 0 || PositiveDimensions == 0;

    /// <summary>
    /// True when the space is Euclidean in the sense used by this library, which here means q = 0.
    /// </summary>
    public override bool IsEuclidean => NegativeDimensions == 0;

    /// <summary>
    /// Always false. A Witt space is never Galilean.
    /// </summary>
    public override bool IsGalilean => false;

    /// <summary>
    /// True only in the 1-dimensional case diag(−1), where there are no null pairs, no positive directions and one dimension. The flag describes the matrix in the user's coordinates.
    /// </summary>
    public override bool IsMinkowski => NullPairCount == 0 && PositiveDimensions == 0 && Dimensions == 1;

    /// <summary>
    /// True when the metric has no null pairs, which means the metric matrix is diagonal in the user's coordinates.
    /// </summary>
    public override bool IsDiagonal => NullPairCount == 0;

    /// <summary>
    /// True when the metric has no null pairs, which means the metric matrix is canonical (entries in {−1, 0, +1}) in the user's coordinates.
    /// </summary>
    public override bool IsCanonical => NullPairCount == 0;

    /// <summary>
    /// Always true. Every Witt space is pseudo-Euclidean.
    /// </summary>
    public override bool IsPseudoEuclidean => true;

    /// <summary>
    /// The determinant sign of the metric, which is (−1)^q. It is +1 when q is even and −1 when q is odd.
    /// </summary>
    public override DeterminantData MetricMatrixDeterminant
        => NegativeDimensions % 2 == 0 ? DeterminantData.One : DeterminantData.NegativeOne;

    /// <summary>
    /// The number p of positive directions.
    /// </summary>
    public int PositiveDimensions { get; }

    /// <summary>
    /// The number q of negative directions.
    /// </summary>
    public int NegativeDimensions { get; }

    /// <summary>
    /// The number of null pairs, min(p, q). Each pair occupies two coordinates and contributes a [[0, 1], [1, 0]] block to the metric.
    /// </summary>
    public int NullPairCount => Math.Min(PositiveDimensions, NegativeDimensions);

    /// <summary>
    /// The length of the tail of ±1 entries after the null pairs, |p − q|.
    /// </summary>
    public int TailDimensions => Math.Abs(PositiveDimensions - NegativeDimensions);

    /// <summary>
    /// The number of tail coordinates, which is the same value as TailDimensions.
    /// </summary>
    public int EuclideanDimensions => TailDimensions;

    /// <summary>
    /// The sign of the tail entries: +1 when p ≥ q, otherwise −1.
    /// </summary>
    public double TailSign => PositiveDimensions >= NegativeDimensions ? 1.0 : -1.0;

    /// <summary>
    /// Creates a Witt space with p positive and q negative directions and builds its metric matrix.
    /// </summary>
    /// <param name="positiveDimensions">The number p of positive directions. Must be non-negative.</param>
    /// <param name="negativeDimensions">The number q of negative directions. Must be non-negative.</param>
    /// <param name="tolerances">The numerical tolerances to store in the base class.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when p or q is negative.</exception>
    /// <exception cref="ArgumentException">Thrown when p and q are both zero.</exception>
    private WittQuadraticSpace(int positiveDimensions, int negativeDimensions, NumericalLinearAlgebraTolerances tolerances)
        : base(positiveDimensions + negativeDimensions, tolerances)
    {
        // Reject negative counts and the empty space.
        if (negativeDimensions < 0) throw new ArgumentOutOfRangeException(nameof(negativeDimensions));
        if (positiveDimensions < 0) throw new ArgumentOutOfRangeException(nameof(positiveDimensions));
        if (positiveDimensions == 0 && negativeDimensions == 0)
            throw new ArgumentException("At least one dimension must be positive.");

        PositiveDimensions = positiveDimensions;
        NegativeDimensions = negativeDimensions;

        var dim       = Dimensions;
        var nullPairs = NullPairCount;
        var tailDim   = TailDimensions;
        var tailSign  = TailSign;

        var matrix = RealMatrix.Build.Sparse(dim, dim);

        // Each null pair (2i, 2i + 1) carries the block [[0, 1], [1, 0]].
        for (var i = 0; i < nullPairs; i++)
        {
            var idx = 2 * i;
            matrix[idx, idx + 1] = 1.0;
            matrix[idx + 1, idx] = 1.0;
        }

        // The tail after the null pairs is diagonal with the common sign.
        for (var i = 0; i < tailDim; i++)
            matrix[2 * nullPairs + i, 2 * nullPairs + i] = tailSign;

        // M² = I, so the inverse is the matrix itself.
        MetricMatrix = matrix;
        MetricMatrixInverse = matrix;
    }

    /// <summary>
    /// Converts a canonical similitude into a Witt similitude. Each canonical reflection normal is mapped to Witt coordinates by H, and the scale is kept. A similitude with no reflections becomes the identity similitude with that scale.
    /// </summary>
    /// <param name="canonical">The canonical similitude to convert.</param>
    /// <returns>The equivalent Witt similitude.</returns>
    private WittSimilitude FromCanonicalSimilitude(CanonicalSimilitude canonical)
    {
        var dim = Dimensions;
        var canonNormals = canonical.ReflectionVectorsMatrix;
        var k = canonNormals.ColumnCount;

        // No reflections: the similitude is a pure scalar.
        if (k == 0)
            return IdentitySimilitude(canonical.ScalingFactor);

        // Map every canonical normal column to Witt coordinates with H.
        var source = QuadraticSpacesUtils.ColumnMajorValuesOf(canonNormals);
        var normals = new DenseMatrix(dim, k);
        var values = normals.Values;

        for (var c = 0; c < k; c++)
            CanonicalToWitt(source.AsSpan(c * dim, dim), values.AsSpan(c * dim, dim));

        return new WittSimilitude(this, normals, canonical.ScalingFactor);
    }

    /// <summary>
    /// Converts one vector from Witt coordinates to canonical coordinates, y = Hᵀ·x. Each null pair (a, b) becomes the plus entry (a + b)/√2 and the minus entry (a − b)/√2, and tail entries are copied unchanged.
    /// </summary>
    /// <param name="x">The input vector in Witt coordinates, of length Dimensions.</param>
    /// <param name="y">The output span in canonical coordinates, of length Dimensions.</param>
    private void WittToCanonical(ReadOnlySpan<double> x, Span<double> y)
    {
        var r = NullPairCount;
        var t = TailDimensions;
        var negativeStart = r + t;

        // Null pair k: plus entry at index k, minus entry at index negativeStart + k.
        for (var k = 0; k < r; k++)
        {
            var a = x[2 * k];
            var b = x[2 * k + 1];
            y[k] = (a + b) * InvSqrt2;
            y[negativeStart + k] = (a - b) * InvSqrt2;
        }

        // Tail entries keep their values and move to the block that follows the plus entries.
        x.Slice(2 * r, t).CopyTo(y.Slice(r, t));
    }

    /// <summary>
    /// Converts one vector from canonical coordinates to Witt coordinates, y = H·x. The plus and minus entries (a, b) of each null pair become (a + b)/√2 and (a − b)/√2, and tail entries are copied unchanged.
    /// </summary>
    /// <param name="x">The input vector in canonical coordinates, of length Dimensions.</param>
    /// <param name="y">The output span in Witt coordinates, of length Dimensions.</param>
    private void CanonicalToWitt(ReadOnlySpan<double> x, Span<double> y)
    {
        var r = NullPairCount;
        var t = TailDimensions;
        var negativeStart = r + t;

        // Null pair k: the plus entry is at index k and the minus entry is at index negativeStart + k.
        for (var k = 0; k < r; k++)
        {
            var a = x[k];
            var b = x[negativeStart + k];
            y[2 * k] = (a + b) * InvSqrt2;
            y[2 * k + 1] = (a - b) * InvSqrt2;
        }

        // Tail entries keep their values and move to the block that follows the null pairs.
        x.Slice(r, t).CopyTo(y.Slice(2 * r, t));
    }

    /// <summary>
    /// Combines the columns of a matrix stored column-major with H on the right (when toCanonical is true, giving X·H) or with Hᵀ on the right (when false, giving X·Hᵀ). Each output column is a weighted sum of input columns with weights 1/√2 and ±1/√2, and tail columns are copied.
    /// </summary>
    /// <param name="source">The input values in column-major order, rows × rows in length.</param>
    /// <param name="destination">The output values in column-major order, rows × rows in length.</param>
    /// <param name="rows">The number of rows, which equals Dimensions.</param>
    /// <param name="toCanonical">True to build X·H (Witt to canonical), false to build X·Hᵀ (canonical to Witt).</param>
    private void MapColumnIndices(double[] source, double[] destination, int rows, bool toCanonical)
    {
        var r = NullPairCount;
        var t = TailDimensions;
        var negativeStart = r + t;

        // Each null pair contributes a plus and a minus output column built from two input columns.
        for (var k = 0; k < r; k++)
        {
            int sourceA, sourceB, destinationPlus, destinationMinus;

            if (toCanonical)
            {
                sourceA = 2 * k; sourceB = 2 * k + 1;
                destinationPlus = k; destinationMinus = negativeStart + k;
            }
            else
            {
                sourceA = k; sourceB = negativeStart + k;
                destinationPlus = 2 * k; destinationMinus = 2 * k + 1;
            }

            var offA = sourceA * rows;
            var offB = sourceB * rows;
            var offPlus = destinationPlus * rows;
            var offMinus = destinationMinus * rows;

            for (var i = 0; i < rows; i++)
            {
                var a = source[offA + i];
                var b = source[offB + i];
                destination[offPlus + i] = (a + b) * InvSqrt2;
                destination[offMinus + i] = (a - b) * InvSqrt2;
            }
        }

        // Tail columns are copied as whole columns, between the blocks that follow the plus and the null-pair layouts.
        var tailSource = toCanonical ? 2 * r : r;
        var tailDestination = toCanonical ? r : 2 * r;
        Array.Copy(source, tailSource * rows, destination, tailDestination * rows, t * rows);
    }

    /// <summary>
    /// Returns the coordinate transform used by the base class. It is the identity matrix when the space is positive definite, so that M = LᵀL with L = I. Otherwise it is null.
    /// </summary>
    /// <returns>The n × n identity matrix when IsPositiveDefinite is true, otherwise null.</returns>
    protected internal override RealMatrix? GetMetricCoordinateTransform()
        => IsPositiveDefinite ? RealMatrix.Build.DiagonalIdentity(Dimensions) : null;

    /// <summary>
    /// Tests whether an isometry A (with Aᵀ·M·A = M) lies in the image of the exponential map.
    /// With no null pairs the metric is ±I and the definite test is used. Otherwise the test is run in canonical coordinates, where the matrix is first mapped by H.
    /// </summary>
    /// <param name="isometry">The isometry to test, an n × n matrix.</param>
    /// <returns>True when the isometry is in the exponential image.</returns>
    protected internal override bool IsIsometryInExpImage(RealMatrix isometry)
        => NullPairCount == 0
            ? IsIsometryInExpImageCore(isometry, definite: true)
            : CanonicalSpace.IsIsometryInExpImage(MapMatrixToCanonical(isometry));

    /// <summary>
    /// Computes the exponential exp(L) of an isometry generator L. The computation is exp(L) = H·exp(Hᵀ·L·H)·Hᵀ, where the inner exponential is the canonical one.
    /// </summary>
    /// <param name="generator">The metric-skew generator L, an n × n matrix.</param>
    /// <returns>The n × n isometry exp(L) in Witt coordinates.</returns>
    /// <exception cref="ArgumentNullException">Thrown when generator is null.</exception>
    protected internal override RealMatrix ExpOfIsometryGeneratorCore(RealMatrix generator)
    {
        ArgumentNullException.ThrowIfNull(generator);

        return MapMatrixFromCanonical(
            CanonicalSpace.ExpOfGeneratorCore(MapMatrixToCanonical(generator))
        );
    }

    /// <summary>
    /// Reports whether the space is valid. The constructor already validates the signature, so this always returns true.
    /// </summary>
    /// <returns>Always true.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool IsValid() => true;

    /// <summary>
    /// Reports whether another Witt space has the same metric. Two spaces match when they are the same object or have equal dimension, p and q.
    /// </summary>
    /// <param name="metric">The space to compare with.</param>
    /// <returns>True when the two spaces have the same signature.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool IsSameMetric(WittQuadraticSpace metric)
    {
        return ReferenceEquals(this, metric) || (
            Dimensions == metric.Dimensions &&
            PositiveDimensions == metric.PositiveDimensions &&
            NegativeDimensions == metric.NegativeDimensions
        );
    }

    /// <summary>
    /// Computes aᵀ·M·v for an n × p matrix a and an n-vector v, which gives a p-vector.
    /// </summary>
    /// <param name="a">An n × p matrix whose row count equals Dimensions.</param>
    /// <param name="v">An n-vector.</param>
    /// <returns>The p-vector aᵀ·(M·v).</returns>
    /// <exception cref="ArgumentException">Thrown when the row count of a or the length of v does not equal Dimensions.</exception>
    internal RealVector TransposeMetricMultiply(RealMatrix a, RealVector v)
    {
        var dim = Dimensions;
        if (a.RowCount != dim || v.Count != dim)
            throw new ArgumentException("Dimension mismatch.");

        var p        = a.ColumnCount;
        var r        = NullPairCount;
        var twoR     = 2 * r;
        var tailSign = TailSign;
        var y        = DenseVector.Build.Dense(p);

        if (a is DenseMatrix da && v is DenseVector dv && y is DenseVector dy)
        {
            // Dense fast path: for each column of a, read the null pairs as a[2k]·v[2k+1] + a[2k+1]·v[2k], then add the tail with its sign.
            var av = da.Values;
            var vv = dv.Values;
            var yv = dy.Values;

            for (var i = 0; i < p; i++)
            {
                var aOff = i * dim;
                var sum  = 0.0;
                for (var pp = 0; pp < r; pp++)
                {
                    var idx = 2 * pp;
                    sum += av[aOff + idx]     * vv[idx + 1]
                         + av[aOff + idx + 1] * vv[idx];
                }
                if (tailSign > 0)
                    for (var k = twoR; k < dim; k++) sum += av[aOff + k] * vv[k];
                else
                    for (var k = twoR; k < dim; k++) sum -= av[aOff + k] * vv[k];
                yv[i] = sum;
            }
            return y;
        }

        // General path: form M·v first, then multiply by aᵀ.
        var Mv = GetMetricWeightedVector(v);
        return a.TransposeThisAndMultiply(Mv);
    }

    /// <summary>
    /// Computes aᵀ·M·b for an n × p matrix a and an n × q matrix b, which gives a p × q matrix.
    /// </summary>
    /// <param name="a">An n × p matrix whose row count equals Dimensions.</param>
    /// <param name="b">An n × q matrix whose row count equals Dimensions.</param>
    /// <returns>The p × q matrix aᵀ·(M·b).</returns>
    /// <exception cref="ArgumentException">Thrown when the row count of a or b does not equal Dimensions.</exception>
    internal RealMatrix TransposeMetricMultiply(RealMatrix a, RealMatrix b)
    {
        var dim = Dimensions;
        if (a.RowCount != dim || b.RowCount != dim)
            throw new ArgumentException("Row counts must match Dimensions.");

        var p        = a.ColumnCount;
        var q        = b.ColumnCount;
        var r        = NullPairCount;
        var twoR     = 2 * r;
        var tailSign = TailSign;

        if (a is DenseMatrix da && b is DenseMatrix db)
        {
            // Dense fast path: each entry of the result is a column of a paired with a column of b through the metric, applied entry by entry.
            var av = da.Values;
            var bv = db.Values;
            var c  = (DenseMatrix)DenseMatrix.Build.Dense(p, q);
            var cv = c.Values;

            for (var j = 0; j < q; j++)
            {
                var bOff = j * dim;
                for (var i = 0; i < p; i++)
                {
                    var aOff = i * dim;
                    var sum  = 0.0;
                    for (var pp = 0; pp < r; pp++)
                    {
                        var idx = 2 * pp;
                        sum += av[aOff + idx]     * bv[bOff + idx + 1]
                             + av[aOff + idx + 1] * bv[bOff + idx];
                    }
                    if (tailSign > 0)
                        for (var k = twoR; k < dim; k++) sum += av[aOff + k] * bv[bOff + k];
                    else
                        for (var k = twoR; k < dim; k++) sum -= av[aOff + k] * bv[bOff + k];
                    cv[j * p + i] = sum;
                }
            }
            return c;
        }

        // General path: form M·b column by column, then multiply by aᵀ.
        var Mb = GetMetricWeightedColumnVectors(b);
        return a.TransposeThisAndMultiply(Mb);
    }

    /// <summary>
    /// Computes aᵀ·M for an n × p matrix a, which gives a p × n matrix.
    /// </summary>
    /// <param name="a">An n × p matrix whose row count equals Dimensions.</param>
    /// <returns>The p × n matrix aᵀ·M.</returns>
    /// <exception cref="ArgumentException">Thrown when the row count of a does not equal Dimensions.</exception>
    internal RealMatrix TransposeMultiplyMetric(RealMatrix a)
    {
        var dim = Dimensions;
        if (a.RowCount != dim)
            throw new ArgumentException("A row count must equal Dimensions.");

        var p        = a.ColumnCount;
        var r        = NullPairCount;
        var twoR     = 2 * r;
        var tailSign = TailSign;

        if (a is DenseMatrix da)
        {
            // Dense path: column 2k of the result is column 2k + 1 of a, and column 2k + 1 is column 2k of a. Tail columns are copied, negated when the tail sign is −1.
            var av     = da.Values;
            var result = (DenseMatrix)DenseMatrix.Build.Dense(p, dim);
            var rv     = result.Values;

            for (var pp = 0; pp < r; pp++)
            {
                var evenIdx = 2 * pp;
                var oddIdx  = evenIdx + 1;
                var colEven = evenIdx * p;
                var colOdd  = oddIdx * p;
                for (var i = 0; i < p; i++)
                {
                    rv[colEven + i] = av[i * dim + oddIdx];
                    rv[colOdd  + i] = av[i * dim + evenIdx];
                }
            }
            if (tailSign > 0)
                for (var k = twoR; k < dim; k++)
                {
                    var colK = k * p;
                    for (var i = 0; i < p; i++) rv[colK + i] = av[i * dim + k];
                }
            else
                for (var k = twoR; k < dim; k++)
                {
                    var colK = k * p;
                    for (var i = 0; i < p; i++) rv[colK + i] = -av[i * dim + k];
                }
            return result;
        }

        return a.Transpose() * MetricMatrix;
    }

    /// <summary>
    /// Replaces each column of m with M times that column, in place.
    /// </summary>
    /// <param name="m">The dense n × c matrix to modify. Its row count must equal Dimensions.</param>
    internal void ApplyMetricInPlaceToColumns(DenseMatrix m)
    {
        var r        = NullPairCount;
        var twoR     = 2 * r;
        var tailSign = TailSign;
        var vals     = m.Values;
        var rows     = m.RowCount;
        var cols     = m.ColumnCount;

        // Within each column, swap the two entries of every null pair and negate the tail when its sign is −1.
        for (var j = 0; j < cols; j++)
        {
            var off = j * rows;
            for (var i = 0; i < r; i++)
            {
                var idx = off + 2 * i;
                (vals[idx], vals[idx + 1]) = (vals[idx + 1], vals[idx]);
            }
            if (tailSign < 0)
                for (var i = off + twoR; i < off + rows; i++) vals[i] = -vals[i];
        }
    }

    /// <summary>
    /// Replaces m with m·M in place, by swapping the columns of each null pair and negating the tail columns when the tail sign is −1.
    /// </summary>
    /// <param name="m">The dense matrix to modify. Its column count must equal Dimensions.</param>
    internal void RightMultiplyByMetricInPlace(DenseMatrix m)
    {
        var r    = NullPairCount;
        var vals = m.Values;
        var rows = m.RowCount;
        var cols = m.ColumnCount;

        // Swap columns 2i and 2i + 1 for every null pair.
        for (var i = 0; i < r; i++)
        {
            var c1 = (2 * i) * rows;
            var c2 = c1 + rows;

            for (var k = 0; k < rows; k++)
                (vals[c1 + k], vals[c2 + k]) = (vals[c2 + k], vals[c1 + k]);
        }

        // Negate the tail columns when the tail sign is −1.
        if (TailSign < 0)
        {
            var end = cols * rows;
            for (var k = 2 * r * rows; k < end; k++)
                vals[k] = -vals[k];
        }
    }

    /// <summary>
    /// Returns m·M as a new matrix, leaving m unchanged.
    /// </summary>
    /// <param name="matrix">The matrix to multiply. Its column count must equal Dimensions.</param>
    /// <returns>A new matrix equal to matrix·M.</returns>
    internal RealMatrix RightMultiplyByMetric(RealMatrix matrix)
    {
        var result = matrix.Clone();
        var nullPairs = NullPairCount;
        var tailSign  = TailSign;

        if (result is DenseMatrix denseMatrix)
        {
            var values = denseMatrix.Values;
            var rows   = denseMatrix.RowCount;

            // Swap the columns of each null pair.
            for (var i = 0; i < nullPairs; i++)
            {
                var col1Offset = (2 * i) * rows;
                var col2Offset = (2 * i + 1) * rows;
                for (var r = 0; r < rows; r++)
                    (values[col1Offset + r], values[col2Offset + r]) =
                        (values[col2Offset + r], values[col1Offset + r]);
            }

            // Negate the tail columns when the tail sign is −1.
            if (tailSign < 0)
            {
                var tailStart = 2 * nullPairs;
                var cols = denseMatrix.ColumnCount;
                for (var j = tailStart; j < cols; j++)
                {
                    var colOff = j * rows;
                    for (var r = 0; r < rows; r++)
                        values[colOff + r] = -values[colOff + r];
                }
            }
        }
        else
        {
            // Generic path: swap columns through the matrix API.
            var n = nullPairs;
            for (var i = 0; i < n; i++)
            {
                var col1 = result.Column(2 * i);
                var col2 = result.Column(2 * i + 1);
                result.SetColumn(2 * i, col2);
                result.SetColumn(2 * i + 1, col1);
            }
            if (tailSign < 0)
            {
                var tailStart = 2 * n;
                for (var j = tailStart; j < result.ColumnCount; j++)
                    result.SetColumn(j, result.Column(j).Negate());
            }
        }
        return result;
    }

    /// <summary>
    /// Replaces a span of values v with M·v in place, swapping each null pair and negating the tail when its sign is −1.
    /// </summary>
    /// <param name="values">The span to modify. Its length must equal Dimensions.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void ApplyMetricInPlace(Span<double> values)
    {
        var r = NullPairCount;
        for (var i = 0; i < r; i++)
        {
            var idx = 2 * i;
            (values[idx], values[idx + 1]) = (values[idx + 1], values[idx]);
        }
        if (TailSign < 0)
        {
            var twoR = 2 * r;
            for (var i = twoR; i < Dimensions; i++)
                values[i] = -values[i];
        }
    }

    /// <summary>
    /// Maps a Witt-coordinate n × n matrix A to canonical coordinates, giving Hᵀ·A·H.
    /// </summary>
    /// <param name="matrix">The matrix to map, an n × n matrix.</param>
    /// <returns>A new dense n × n matrix in canonical coordinates.</returns>
    internal DenseMatrix MapMatrixToCanonical(RealMatrix matrix)
    {
        var n = Dimensions;
        var source = matrix.AsColumnMajorArray() ?? matrix.ToColumnMajorArray();

        // Apply Hᵀ to every column, then combine the columns with H on the right.
        var rows = new double[n * n];
        for (var c = 0; c < n; c++)
            WittToCanonical(source.AsSpan(c * n, n), rows.AsSpan(c * n, n));

        var result = new DenseMatrix(n, n);
        MapColumnIndices(rows, result.Values, n, toCanonical: true);

        return result;
    }

    /// <summary>
    /// Maps a canonical-coordinate n × n matrix B to Witt coordinates, giving H·B·Hᵀ.
    /// </summary>
    /// <param name="matrix">The matrix to map, an n × n matrix.</param>
    /// <returns>A new dense n × n matrix in Witt coordinates.</returns>
    internal DenseMatrix MapMatrixFromCanonical(RealMatrix matrix)
    {
        var n = Dimensions;
        var source = matrix.AsColumnMajorArray() ?? matrix.ToColumnMajorArray();

        // Apply H to every column, then combine the columns with Hᵀ on the right.
        var rows = new double[n * n];
        for (var c = 0; c < n; c++)
            CanonicalToWitt(source.AsSpan(c * n, n), rows.AsSpan(c * n, n));

        var result = new DenseMatrix(n, n);
        MapColumnIndices(rows, result.Values, n, toCanonical: false);

        return result;
    }

    /// <summary>
    /// Maps each column of a canonical-coordinate matrix to Witt coordinates by H.
    /// </summary>
    /// <param name="columns">The column vectors in canonical coordinates. Its row count must equal Dimensions.</param>
    /// <returns>A new dense matrix with the same shape, in Witt coordinates.</returns>
    /// <exception cref="ArgumentException">Thrown when the row count does not equal Dimensions.</exception>
    internal DenseMatrix MapColumnVectorsFromCanonical(RealMatrix columns)
    {
        var n = Dimensions;
        if (columns.RowCount != n)
            throw new ArgumentException("Row count must match the space dimensions.", nameof(columns));

        var k = columns.ColumnCount;
        var source = columns.AsColumnMajorArray() ?? columns.ToColumnMajorArray();
        var result = new DenseMatrix(n, k);

        for (var c = 0; c < k; c++)
            CanonicalToWitt(source.AsSpan(c * n, n), result.Values.AsSpan(c * n, n));

        return result;
    }

    /// <summary>
    /// Maps each column of a Witt-coordinate matrix to canonical coordinates by Hᵀ.
    /// </summary>
    /// <param name="columns">The column vectors in Witt coordinates. Its row count must equal Dimensions.</param>
    /// <returns>A new dense matrix with the same shape, in canonical coordinates.</returns>
    /// <exception cref="ArgumentException">Thrown when the row count does not equal Dimensions.</exception>
    internal DenseMatrix MapColumnVectorsToCanonical(RealMatrix columns)
    {
        var n = Dimensions;
        if (columns.RowCount != n)
            throw new ArgumentException("Row count must match the space dimensions.", nameof(columns));

        var k = columns.ColumnCount;
        var source = columns.AsColumnMajorArray() ?? columns.ToColumnMajorArray();
        var result = new DenseMatrix(n, k);

        for (var c = 0; c < k; c++)
            WittToCanonical(source.AsSpan(c * n, n), result.Values.AsSpan(c * n, n));

        return result;
    }

    /// <summary>
    /// Returns the metric-weighted vector M·v as a new vector.
    /// </summary>
    /// <param name="vector">The vector v. Its length must equal Dimensions.</param>
    /// <returns>A new vector equal to M·v.</returns>
    public override RealVector GetMetricWeightedVector(RealVector vector)
    {
        var result    = vector.Clone();
        var nullPairs = NullPairCount;
        var tailSign  = TailSign;

        if (result is DenseVector denseResult)
        {
            // Dense path: swap the entries of each null pair, then negate the tail when its sign is −1.
            var values = denseResult.Values;
            for (var i = 0; i < nullPairs; i++)
            {
                var idx = 2 * i;
                (values[idx], values[idx + 1]) = (values[idx + 1], values[idx]);
            }
            if (tailSign < 0)
            {
                var tailStart = 2 * nullPairs;
                for (var i = tailStart; i < values.Length; i++)
                    values[i] = -values[i];
            }
        }
        else
        {
            // Generic path: the same operations through the vector indexer.
            for (var i = 0; i < nullPairs; i++)
            {
                var idx = 2 * i;
                (result[idx], result[idx + 1]) = (result[idx + 1], result[idx]);
            }
            if (tailSign < 0)
            {
                var tailStart = 2 * nullPairs;
                for (var i = tailStart; i < result.Count; i++)
                    result[i] = -result[i];
            }
        }
        return result;
    }

    /// <summary>
    /// Returns M·X as a new matrix, applying M to each column of X.
    /// </summary>
    /// <param name="columnVectorMatrix">A matrix whose columns are vectors. Its row count must equal Dimensions.</param>
    /// <returns>A new matrix whose columns are M times the columns of the input.</returns>
    public override RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix)
    {
        var result    = columnVectorMatrix.Clone();
        var nullPairs = NullPairCount;
        var tailSign  = TailSign;

        if (result is DenseMatrix denseResult)
        {
            // Dense path: within each column, swap the entries of every null pair and negate the tail when its sign is −1.
            var values = denseResult.Values;
            var rows = denseResult.RowCount;
            var cols = denseResult.ColumnCount;

            for (var j = 0; j < cols; j++)
            {
                var offset = j * rows;
                for (var i = 0; i < nullPairs; i++)
                {
                    var idx = offset + 2 * i;
                    (values[idx], values[idx + 1]) = (values[idx + 1], values[idx]);
                }
                if (tailSign < 0)
                {
                    var tailStart = offset + 2 * nullPairs;
                    for (var i = tailStart; i < offset + rows; i++)
                        values[i] = -values[i];
                }
            }
        }
        else
        {
            // Generic path: swap the rows of each null pair and negate the tail rows through the matrix API.
            var n = nullPairs;
            for (var i = 0; i < n; i++)
            {
                var idx = 2 * i;
                var row1 = result.Row(idx);
                var row2 = result.Row(idx + 1);
                result.SetRow(idx, row2);
                result.SetRow(idx + 1, row1);
            }
            if (tailSign < 0)
            {
                var tailStart = 2 * n;
                for (var i = tailStart; i < result.RowCount; i++)
                    result.SetRow(i, result.Row(i).Negate());
            }
        }
        return result;
    }

    /// <summary>
    /// Returns the entry (i, j) of the metric matrix M. Rows in a null pair give 1 at the partner column, and tail rows give the tail sign on the diagonal.
    /// </summary>
    /// <param name="i">The zero-based row index.</param>
    /// <param name="j">The zero-based column index.</param>
    /// <returns>The value of M at (i, j).</returns>
    /// <exception cref="IndexOutOfRangeException">Thrown when i or j is outside 0 to Dimensions − 1.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override double MetricMatrixItem(int i, int j)
    {
        if ((uint)i >= (uint)Dimensions || (uint)j >= (uint)Dimensions)
            throw new IndexOutOfRangeException();

        var twoR = 2 * NullPairCount;
        return i < twoR
            ? ((i ^ 1) == j ? 1.0 : 0.0)
            : (i == j ? TailSign : 0.0);
    }

    /// <summary>
    /// Returns the diagonal of the metric matrix as a new vector: zeros for the null-pair coordinates and the tail sign for the tail coordinates.
    /// </summary>
    /// <returns>A vector of length Dimensions with the diagonal of M.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealVector GetMetricMatrixDiagonal()
    {
        var diag = RealVector.Build.Dense(Dimensions, 0d);
        var twoR = 2 * NullPairCount;
        var sign = TailSign;
        for (var i = twoR; i < Dimensions; i++)
            diag[i] = sign;
        return diag;
    }

    /// <summary>
    /// Returns the diagonal entry i of the metric matrix: 0 for coordinates in a null pair and the tail sign for tail coordinates.
    /// </summary>
    /// <param name="i">The zero-based coordinate index.</param>
    /// <returns>The diagonal entry of M at i.</returns>
    /// <exception cref="IndexOutOfRangeException">Thrown when i is outside 0 to Dimensions − 1.</exception>
    public override double MetricMatrixDiagonalItem(int i)
    {
        if ((uint)i >= (uint)Dimensions)
            throw new IndexOutOfRangeException();

        return i < 2 * NullPairCount ? 0.0 : TailSign;
    }

    /// <summary>
    /// Computes the inner product ⟨u, v⟩ = uᵀ·M·v. The sum runs over the coordinates in index order, with each term uᵢ·(M·v)ᵢ.
    /// </summary>
    /// <param name="u">The first vector. Its length must equal Dimensions.</param>
    /// <param name="v">The second vector. Its length must equal Dimensions.</param>
    /// <returns>The value of ⟨u, v⟩.</returns>
    /// <exception cref="ArgumentNullException">Thrown when u or v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the length of u or v does not equal Dimensions.</exception>
    public override double InnerProduct(RealVector u, RealVector v)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        var dim = Dimensions;
        if (u.Count != dim || v.Count != dim)
            throw new ArgumentException("Vector dimension mismatch.");

        // Form M·v in a stack buffer when it is small enough, then take the dot product with u.
        Span<double> mv = dim <= QuadraticSpacesUtils.StackAllocThreshold ? stackalloc double[dim] : new double[dim];
        QuadraticSpacesUtils.ApplyWittMetric(QuadraticSpacesUtils.ValuesOf(v), mv, NullPairCount, TailSign);

        return QuadraticSpacesUtils.Dot(QuadraticSpacesUtils.ValuesOf(u), mv);
    }

    /// <summary>
    /// Computes the squared norm ‖v‖² = ⟨v, v⟩. The value is zero for a null vector.
    /// </summary>
    /// <param name="v">The vector. Its length must equal Dimensions.</param>
    /// <returns>The value of ⟨v, v⟩.</returns>
    public override double NormSquared(RealVector v)
        => InnerProduct(v, v);

    /// <summary>
    /// Computes the squared distance ⟨u − v, u − v⟩ between two vectors in this metric.
    /// </summary>
    /// <param name="u">The first vector. Its length must equal Dimensions.</param>
    /// <param name="v">The second vector. Its length must equal Dimensions.</param>
    /// <returns>The value of ⟨u − v, u − v⟩.</returns>
    /// <exception cref="ArgumentNullException">Thrown when u or v is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the length of u or v does not equal Dimensions.</exception>
    public override double DistanceSquared(RealVector u, RealVector v)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        var dim = Dimensions;
        if (u.Count != dim || v.Count != dim)
            throw new ArgumentException("Vector dimension mismatch.");

        // Form the difference w = u − v, then evaluate wᵀ·M·w.
        var w = new double[dim];
        QuadraticSpacesUtils.Difference(QuadraticSpacesUtils.ValuesOf(u), QuadraticSpacesUtils.ValuesOf(v), w);

        Span<double> mw = dim <= QuadraticSpacesUtils.StackAllocThreshold ? stackalloc double[dim] : new double[dim];
        QuadraticSpacesUtils.ApplyWittMetric(w, mw, NullPairCount, TailSign);

        return QuadraticSpacesUtils.Dot(w, mw);
    }

    /// <summary>
    /// Returns the scalar weight of the inverse of the pseudoscalar. It is the sign of det(M)⁻¹, which equals the sign of det(M) because M⁻¹ = M, negated when the extension method ReverseIsNegativeOfGrade reports a negative sign for the dimension.
    /// </summary>
    /// <returns>+1 or −1.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override double InversePseudoscalarWeight()
    {
        // Sign of det M, which is (−1)^q.
        var detInverse = (NegativeDimensions & 1) == 0 ? 1.0 : -1.0;
        return Dimensions.ReverseIsNegativeOfGrade() ? -detInverse : detInverse;
    }

    /// <summary>
    /// Creates the scalar subspace with the given weight. Its basis is empty, so it has no vectors.
    /// </summary>
    /// <param name="weight">The weight of the subspace.</param>
    /// <returns>A Witt subspace representing the scalars.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override WittSubspace Scalar(double weight = 1)
        => new WittSubspace(this, RealMatrix.Build.Dense(Dimensions, 0), weight, true);

    /// <summary>
    /// Creates the pseudoscalar subspace, whose basis is the identity matrix (all n coordinate vectors), with the given weight.
    /// </summary>
    /// <param name="weight">The weight of the subspace.</param>
    /// <returns>A Witt subspace spanning the whole space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override WittSubspace Pseudoscalar(double weight = 1)
        => new WittSubspace(this, SparseMatrix.CreateIdentity(Dimensions), weight, true);

    /// <summary>
    /// Creates a subspace spanned by the columns of the given basis matrix.
    /// </summary>
    /// <param name="basisVectors">The basis vectors as columns. Its row count must equal Dimensions.</param>
    /// <param name="weight">The weight of the subspace.</param>
    /// <param name="assumeOrthonormal">When true, the basis is taken as already orthonormal and is not re-orthogonalised.</param>
    /// <returns>A Witt subspace.</returns>
    public override WittSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)
        => new WittSubspace(this, basisVectors, weight, assumeOrthonormal);

    /// <summary>
    /// Wraps a coefficient matrix C as a bivector of this space.
    /// </summary>
    /// <param name="coefficientMatrix">The skew-symmetric coefficient matrix C of the bivector.</param>
    /// <returns>A Witt bivector with coefficient matrix C.</returns>
    public override WittBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix)
        => new WittBivector(this, coefficientMatrix);

    /// <summary>
    /// Converts a bivector coefficient matrix C into its isometry generator L = C·M.
    /// </summary>
    /// <param name="bivector">The coefficient matrix C.</param>
    /// <returns>A new matrix L = C·M.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector)
        => RightMultiplyByMetric(bivector);

    /// <summary>
    /// Recovers the bivector coefficient matrix C from an isometry generator L by projecting the product L·M onto its skew-symmetric part, C = (L·M − (L·M)ᵀ) / 2.
    /// For a metric-skew L this gives back the coefficient matrix from which L was built.
    /// </summary>
    /// <param name="bivector">The isometry generator L, an n × n matrix.</param>
    /// <returns>A new skew-symmetric n × n coefficient matrix.</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when bivector is not n × n.</exception>
    public override RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        var n = Dimensions;
        if (bivector.RowCount != n || bivector.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(bivector));

        // K = L·M, computed on a copy of L.
        var k = DenseMatrix.OfMatrix(bivector);
        RightMultiplyByMetricInPlace(k);
        var kv = k.Values;

        var result = new DenseMatrix(n, n);
        var c = result.Values;

        // Fill the upper triangle with (K(i, j) − K(j, i)) / 2 and mirror it with the opposite sign.
        for (var j = 0; j < n; j++)
        {
            for (var i = 0; i < j; i++)
            {
                var cij = 0.5 * (kv[j * n + i] - kv[i * n + j]);
                c[j * n + i] = cij;
                c[i * n + j] = -cij;
            }
        }

        return result;
    }

    /// <summary>
    /// Recovers an isometry generator L from a rotor (isometry) matrix R through the canonical logarithm, then projects the result onto the metric-skew matrices of this space.
    /// </summary>
    /// <param name="rotor">The isometry R, an n × n matrix.</param>
    /// <returns>A new metric-skew generator L, an n × n matrix.</returns>
    /// <exception cref="ArgumentNullException">Thrown when rotor is null.</exception>
    /// <exception cref="ArgumentException">Thrown when rotor is not n × n.</exception>
    public override RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor)
    {
        ArgumentNullException.ThrowIfNull(rotor);

        var dim = Dimensions;
        if (rotor.RowCount != dim || rotor.ColumnCount != dim)
            throw new ArgumentException("Rotor matrix must match the space dimensions.", nameof(rotor));

        // Take the logarithm in canonical coordinates, map back to Witt coordinates, and enforce metric skew-symmetry.
        var canonicalLog = CanonicalSpace.BivectorIsometryGeneratorMatrixFromRotorMatrix(MapMatrixToCanonical(rotor));

        var generator = MapMatrixFromCanonical(canonicalLog);
        generator.EnforceWittMetricSkewSymmetryInPlace(NullPairCount, TailSign);

        return generator;
    }

    /// <summary>
    /// Creates a similitude from its reflection normals and scale factor.
    /// </summary>
    /// <param name="normalVectors">The reflection normals as columns, in Witt coordinates.</param>
    /// <param name="scalingFactor">The scale s of the similitude.</param>
    /// <returns>A Witt similitude s·H(n₀)·H(n₁)⋯.</returns>
    public override WittSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1)
        => new WittSimilitude(this, normalVectors, scalingFactor);

    /// <summary>
    /// Computes the similitude exp(L) of a bivector isometry generator L. The exponential is taken in canonical coordinates, where it is the canonical generator exponential, and the result is converted back to Witt coordinates.
    /// </summary>
    /// <param name="bivector">The metric-skew generator L, an n × n matrix.</param>
    /// <returns>The Witt similitude with scale 1 and the reflection normals of exp(L).</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when bivector is not n × n or is not metric skew-symmetric.</exception>
    public override WittSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        var dim = Dimensions;
        if (bivector.RowCount != dim || bivector.ColumnCount != dim)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(bivector));

        if (!IsMetricSkewSymmetric(bivector))
            throw new ArgumentException("Matrix is not a bivector isometry generator (metric skew-symmetric) of this space.", nameof(bivector));

        // Exponentiate the canonical image of L, then factor the resulting isometry into reflections.
        var canonRotor = CanonicalSpace.ExpOfGeneratorCore(MapMatrixToCanonical(bivector));
        return FromCanonicalSimilitude(CanonicalSpace.SimilitudeFromIsometryCore(canonRotor, 1.0));
    }

    /// <summary>
    /// Builds the similitude with scale s from a metric isometry A, which satisfies Aᵀ·M·A = M. The isometry is mapped to canonical coordinates and factored there.
    /// </summary>
    /// <param name="matrix">The isometry A, an n × n matrix.</param>
    /// <param name="scale">The finite scale factor s.</param>
    /// <returns>The Witt similitude with scale s.</returns>
    /// <exception cref="ArgumentNullException">Thrown when matrix is null.</exception>
    /// <exception cref="ArgumentException">Thrown when matrix is not n × n, when scale is not finite, or when matrix is not a metric isometry.</exception>
    public override WittSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        var dim = Dimensions;
        if (matrix.RowCount != dim || matrix.ColumnCount != dim)
            throw new ArgumentException("Matrix must be square and match the space dimensions.", nameof(matrix));

        if (!double.IsFinite(scale))
            throw new ArgumentException("Scaling factor must be finite.", nameof(scale));

        if (!IsMetricIsometry(matrix))
            throw new ArgumentException("Matrix is not a metric isometry of this space.", nameof(matrix));

        return FromCanonicalSimilitude(CanonicalSpace.SimilitudeFromIsometryCore(MapMatrixToCanonical(matrix), scale));
    }

    /// <summary>
    /// Builds the similitude exp(L) from a bivector coefficient matrix C, using L = C·M.
    /// </summary>
    /// <param name="bivector">The skew-symmetric coefficient matrix C, an n × n matrix.</param>
    /// <returns>The Witt similitude with scale 1 and the reflection normals of exp(C·M).</returns>
    /// <exception cref="ArgumentNullException">Thrown when bivector is null.</exception>
    /// <exception cref="ArgumentException">Thrown when bivector is not n × n or is not skew-symmetric.</exception>
    public override WittSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        var dim = Dimensions;
        if (bivector.RowCount != dim || bivector.ColumnCount != dim)
            throw new ArgumentException("Bivector matrix must match the space dimensions.", nameof(bivector));

        var coefficients = DenseMatrix.OfMatrix(bivector);
        if (!QuadraticSpacesUtils.IsNearSkewSymmetric(coefficients.Values, dim, Tolerances.Zero))
            throw new ArgumentException("Not skew-symmetric.", nameof(bivector));

        // Make the copy exactly skew, form the generator L = C·M, and exponentiate in canonical coordinates.
        coefficients.EnforceSkewSymmetryInPlace();
        RightMultiplyByMetricInPlace(coefficients);         // L = C·M

        var canonRotor = CanonicalSpace.ExpOfGeneratorCore(MapMatrixToCanonical(coefficients));
        return FromCanonicalSimilitude(CanonicalSpace.SimilitudeFromIsometryCore(canonRotor, 1.0));
    }

    /// <summary>
    /// Returns the invariant eigenspaces of a linear map, keyed by complex eigenvalue. The work is delegated to GetGeneralizedEigenspaces.
    /// </summary>
    /// <param name="linearMap">The linear map, an n × n matrix.</param>
    /// <returns>A dictionary from each eigenvalue to its Witt subspace.</returns>
    public override Dictionary<Complex, WittSubspace> GetInvariantEigenspaces(RealMatrix linearMap)
    {
        return GetGeneralizedEigenspaces(linearMap);
    }

    /// <summary>
    /// Returns a random orthonormal (isometry) matrix using a new Random instance.
    /// </summary>
    /// <returns>A random isometry matrix of this space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomOrthonormalMatrix()
        => RandomOrthonormalMatrix(new Random());

    /// <summary>
    /// Returns a random isometry of this space, drawn with the shared metric-orthogonal kernel in canonical
    /// coordinates and mapped to Witt coordinates by H, so that the same seed gives the same matrix as the
    /// Euclidean, canonical and Sylvester representations of the same metric (H is the identity when the space
    /// is positive definite, in which case the matrix is returned bit-for-bit unchanged).
    /// </summary>
    /// <param name="randomGenerator">The random source.</param>
    /// <param name="minValue">Accepted for signature compatibility. It is not used.</param>
    /// <param name="maxValue">Accepted for signature compatibility. It is not used.</param>
    /// <returns>A random isometry matrix of this space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var canonOrthonormal = CanonicalSpace.RandomOrthonormalMatrix(randomGenerator, minValue, maxValue);
        return MapMatrixFromCanonical(canonOrthonormal);
    }

    /// <summary>
    /// Returns a random bivector isometry generator L = C·M, where C is a random skew-symmetric coefficient matrix with entries in [minValue, maxValue].
    /// </summary>
    /// <param name="randomGenerator">The random source.</param>
    /// <param name="minValue">The lower bound of the random coefficients.</param>
    /// <param name="maxValue">The upper bound of the random coefficients.</param>
    /// <returns>A random metric-skew generator matrix.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var C = randomGenerator.GetMathNetRealSkewSymmetricDenseMatrix(Dimensions, minValue, maxValue);
        return RightMultiplyByMetric(C);
    }

    /// <summary>
    /// Returns the canonical space with the same signature (p, q, 0) and the same tolerances.
    /// </summary>
    /// <returns>A canonical quadratic space with p positive and q negative directions and no zero directions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalQuadraticSpace ToCanonicalSpace()
        => CanonicalQuadraticSpace.FromSignature(PositiveDimensions, NegativeDimensions, 0, Tolerances);

    /// <summary>
    /// Returns the orthogonal Hadamard-type matrix H, built once and cached. Its column c is the Witt image of the canonical basis vector e[c], so the map from canonical to Witt coordinates is x ↦ H·x and the inverse map is x ↦ Hᵀ·x.
    /// The columns are, in order: (e[2c] + e[2c+1])/√2 for each null pair c; the unit vector of each tail coordinate; and (e[2c] − e[2c+1])/√2 for each null pair c, which maps to the negative canonical direction.
    /// </summary>
    /// <returns>The n × n orthogonal matrix H.</returns>
    public RealMatrix GetHadamardMatrix()
    {
        if (_hadamardMatrix is not null) return _hadamardMatrix;

        var dim = Dimensions;
        var nullPairs = NullPairCount;
        var tailDim = TailDimensions;
        var timelikeStart = nullPairs + tailDim;

        var h = new DenseMatrix(dim, dim);
        var vals = h.Values;

        // Plus columns: (e[2c] + e[2c+1])/√2 for each null pair c.
        for (var c = 0; c < nullPairs; c++)
        {
            var idx0 = 2 * c;
            var dstOff = c * dim;
            vals[dstOff + idx0] = InvSqrt2;
            vals[dstOff + idx0 + 1] = InvSqrt2;
        }

        // Tail columns: the unit vectors of the tail coordinates.
        for (var c = 0; c < tailDim; c++)
            vals[(nullPairs + c) * dim + (2 * nullPairs + c)] = 1.0;

        // Minus columns: (e[2c] − e[2c+1])/√2 for each null pair c.
        for (var c = 0; c < nullPairs; c++)
        {
            var idx0 = 2 * c;
            var dstOff = (timelikeStart + c) * dim;
            vals[dstOff + idx0] = InvSqrt2;
            vals[dstOff + idx0 + 1] = -InvSqrt2;
        }

        _hadamardMatrix = h;
        return _hadamardMatrix;
    }

    /// <summary>
    /// Returns the inverse of the Hadamard-type matrix H. Because H is orthogonal, the inverse is its transpose Hᵀ. It is built once and cached.
    /// </summary>
    /// <returns>The n × n matrix Hᵀ.</returns>
    public RealMatrix GetHadamardMatrixInverse()
        => _hadamardMatrixInverse ??= GetHadamardMatrix().Transpose();

    /// <summary>
    /// Builds the Sylvester space that is equivalent to this Witt space. Its orthogonal factor is H, or U·H when an orthogonal matrix U is supplied. Both are formed in Witt coordinates, and the canonical metric is kept.
    /// </summary>
    /// <param name="orthogonalMatrix">An optional orthogonal n × n matrix U. When null, H is used directly.</param>
    /// <returns>The Sylvester space with the canonical metric and orthogonal factor Q.</returns>
    /// <exception cref="ArgumentException">Thrown when orthogonalMatrix is not n × n.</exception>
    public override SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)
    {
        var metricSpace = ToCanonicalSpace();

        if (orthogonalMatrix is null)
            return SylvesterQuadraticSpace.Sylvester(metricSpace, GetHadamardMatrix());

        var dim = Dimensions;
        if (orthogonalMatrix.RowCount != dim || orthogonalMatrix.ColumnCount != dim)
            throw new ArgumentException("Orthogonal matrix must match the space dimensions.", nameof(orthogonalMatrix));

        var nullPairs = NullPairCount;
        var tailDim = TailDimensions;
        var timelikeStart = nullPairs + tailDim;

        // Q = U·H, column by column. Each plus or minus column is (U's column 2c ± U's column 2c+1)/√2, and each tail column is copied from U.
        var u = QuadraticSpacesUtils.ColumnMajorValuesOf(orthogonalMatrix);
        var q = new DenseMatrix(dim, dim);
        var qVals = q.Values;

        for (var c = 0; c < nullPairs; c++)
        {
            var srcOff0 = (2 * c) * dim;
            var srcOff1 = (2 * c + 1) * dim;
            var plusOff = c * dim;
            var minusOff = (timelikeStart + c) * dim;

            for (var r = 0; r < dim; r++)
            {
                var a = u[srcOff0 + r];
                var b = u[srcOff1 + r];
                qVals[plusOff + r] = (a + b) * InvSqrt2;
                qVals[minusOff + r] = (a - b) * InvSqrt2;
            }
        }

        for (var c = 0; c < tailDim; c++)
            Array.Copy(u, (2 * nullPairs + c) * dim, qVals, (nullPairs + c) * dim, dim);

        return SylvesterQuadraticSpace.Sylvester(metricSpace, q);
    }
}
