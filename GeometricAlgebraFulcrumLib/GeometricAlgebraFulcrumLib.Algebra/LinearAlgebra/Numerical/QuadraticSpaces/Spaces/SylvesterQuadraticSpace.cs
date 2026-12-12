using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

using RealMatrix = Matrix<double>;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

/// <summary>
/// A quadratic space whose metric matrix is M = Q·diag(s∘η)·Qᵀ, where Q is an orthogonal frame, s is a vector of
/// strictly positive squared scales and η is the diagonal of a canonical base metric. The base space is linked to
/// this space by the invertible map T = diag(√s)·Qᵀ, so that Tᵀ·diag(η)·T = M. All coordinate maps, the
/// similitude factorisations and the random generators are carried out in the base coordinates and mapped back.
/// </summary>
public class SylvesterQuadraticSpace :
    QuadraticSpace<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude>
{

    /// <summary>
    /// Tests whether every entry of a pattern except the last is +1.
    /// </summary>
    /// <param name="pattern">The canonical diagonal pattern.</param>
    /// <returns>True when all entries before the last are +1.</returns>
    private static bool IsPrefixAllPositive(int[] pattern)
    {
        for (var i = 0; i < pattern.Length - 1; i++)
            if (pattern[i] != 1) return false;
        return true;
    }

    /// <summary>
    /// Creates the Euclidean space of the given dimension, with unit scales and the identity frame, so M = I.
    /// Tolerances are those of the base space.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <returns>The Euclidean Sylvester space.</returns>
    public static SylvesterQuadraticSpace Euclidean(int dimensions) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Euclidean(dimensions));

    /// <summary>
    /// Creates the Euclidean space of the given dimension with tolerances built from a single zero tolerance.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <param name="zeroTolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The Euclidean Sylvester space.</returns>
    public static SylvesterQuadraticSpace Euclidean(int dimensions, double zeroTolerance) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Euclidean(dimensions),
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));

    /// <summary>
    /// Creates the Euclidean space of the given dimension with the supplied tolerances, whose dimension count is set to
    /// dimensions.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    /// <returns>The Euclidean Sylvester space.</returns>
    public static SylvesterQuadraticSpace Euclidean(int dimensions, NumericalLinearAlgebraTolerances tolerances) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Euclidean(dimensions), tolerances.SetDimensions(dimensions));

    /// <summary>
    /// Creates the semi-Euclidean space with signature parameters p and q, built by the canonical base with unit
    /// scales. No argument checks are made here; they are left to the canonical base.
    /// </summary>
    /// <param name="p">The first signature count passed to the canonical base.</param>
    /// <param name="q">The second signature count passed to the canonical base.</param>
    /// <returns>The semi-Euclidean Sylvester space.</returns>
    public static SylvesterQuadraticSpace SemiEuclidean(int p, int q) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.SemiEuclidean(p, q));

    /// <summary>
    /// Creates the semi-Euclidean space with signature parameters p and q and a single zero tolerance.
    /// </summary>
    /// <param name="p">The first signature count. Must not be negative.</param>
    /// <param name="q">The second signature count. Must not be negative.</param>
    /// <param name="tolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The semi-Euclidean Sylvester space.</returns>
    /// Throws ArgumentOutOfRangeException when p or q is negative.
    public static SylvesterQuadraticSpace SemiEuclidean(int p, int q, double tolerance)
    {
        // Reject negative signature counts before building the base
        if (p < 0 || q < 0) throw new ArgumentOutOfRangeException();
        var dimensions = p + q;
        return new SylvesterQuadraticSpace(CanonicalQuadraticSpace.SemiEuclidean(p, q), NumericalLinearAlgebraTolerances.FromDimensions(dimensions, tolerance));
    }

    /// <summary>
    /// Creates the semi-Euclidean space with signature parameters p and q and the supplied tolerances.
    /// </summary>
    /// <param name="p">The first signature count. Must not be negative.</param>
    /// <param name="q">The second signature count. Must not be negative.</param>
    /// <param name="tolerances">The tolerances to use; their dimension count is set to p + q.</param>
    /// <returns>The semi-Euclidean Sylvester space.</returns>
    /// Throws ArgumentOutOfRangeException when p or q is negative.
    public static SylvesterQuadraticSpace SemiEuclidean(int p, int q, NumericalLinearAlgebraTolerances tolerances)
    {
        // Reject negative signature counts before building the base
        if (p < 0 || q < 0) throw new ArgumentOutOfRangeException();
        var dimensions = p + q;
        return new SylvesterQuadraticSpace(CanonicalQuadraticSpace.SemiEuclidean(p, q), tolerances.SetDimensions(dimensions));
    }

    /// <summary>
    /// Creates the Minkowski space of the given dimension: the canonical Minkowski base with unit scales.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <returns>The Minkowski Sylvester space.</returns>
    public static SylvesterQuadraticSpace Minkowski(int dimensions) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Minkowski(dimensions));

    /// <summary>
    /// Creates the Minkowski space of the given dimension with tolerances built from a single zero tolerance.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <param name="zeroTolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The Minkowski Sylvester space.</returns>
    public static SylvesterQuadraticSpace Minkowski(int dimensions, double zeroTolerance) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Minkowski(dimensions),
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));

    /// <summary>
    /// Creates the Minkowski space of the given dimension with the supplied tolerances.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    /// <returns>The Minkowski Sylvester space.</returns>
    public static SylvesterQuadraticSpace Minkowski(int dimensions, NumericalLinearAlgebraTolerances tolerances) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Minkowski(dimensions), tolerances.SetDimensions(dimensions));

    /// <summary>
    /// Creates the Lorentzian space of the given dimension: the canonical Lorentzian base with unit scales.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <returns>The Lorentzian Sylvester space.</returns>
    public static SylvesterQuadraticSpace Lorentzian(int dimensions) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Lorentzian(dimensions));

    /// <summary>
    /// Creates the Lorentzian space of the given dimension with tolerances built from a single zero tolerance.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <param name="zeroTolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The Lorentzian Sylvester space.</returns>
    public static SylvesterQuadraticSpace Lorentzian(int dimensions, double zeroTolerance) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Lorentzian(dimensions),
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));

    /// <summary>
    /// Creates the Lorentzian space of the given dimension with the supplied tolerances.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    /// <returns>The Lorentzian Sylvester space.</returns>
    public static SylvesterQuadraticSpace Lorentzian(int dimensions, NumericalLinearAlgebraTolerances tolerances) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Lorentzian(dimensions),
            tolerances.SetDimensions(dimensions));

    /// <summary>
    /// Creates the Galilean space of the given dimension: the canonical Galilean base with unit scales.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <returns>The Galilean Sylvester space.</returns>
    public static SylvesterQuadraticSpace Galilean(int dimensions) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Galilean(dimensions));

    /// <summary>
    /// Creates the Galilean space of the given dimension with tolerances built from a single zero tolerance.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <param name="zeroTolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The Galilean Sylvester space.</returns>
    public static SylvesterQuadraticSpace Galilean(int dimensions, double zeroTolerance) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Galilean(dimensions),
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));

    /// <summary>
    /// Creates the Galilean space of the given dimension with the supplied tolerances.
    /// </summary>
    /// <param name="dimensions">The number of dimensions.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    /// <returns>The Galilean Sylvester space.</returns>
    public static SylvesterQuadraticSpace Galilean(int dimensions, NumericalLinearAlgebraTolerances tolerances) =>
        new SylvesterQuadraticSpace(CanonicalQuadraticSpace.Galilean(dimensions), tolerances.SetDimensions(dimensions));

    /// <summary>
    /// Creates a space whose base is the canonical diagonal space with the signs of the given diagonal values and whose
    /// squared scales are their absolute values (1 on zero entries), so M is that diagonal matrix.
    /// </summary>
    /// <param name="metricMatrixDiagonalValues">The diagonal entries of M.</param>
    /// <returns>The diagonal Sylvester space.</returns>
    public static SylvesterQuadraticSpace Diagonal(double[] metricMatrixDiagonalValues) =>
        DiagonalCore(
            RealVector.Build.DenseOfArray(metricMatrixDiagonalValues),
            NumericalLinearAlgebraTolerances.FromDimensions(metricMatrixDiagonalValues.Length)
        );

    /// <summary>
    /// Creates a diagonal space from an array of diagonal values, with tolerances built from a single zero tolerance.
    /// The dimension count is the array length.
    /// </summary>
    /// <param name="metricMatrixDiagonalValues">The diagonal entries of M.</param>
    /// <param name="zeroTolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The diagonal Sylvester space.</returns>
    public static SylvesterQuadraticSpace Diagonal(double[] metricMatrixDiagonalValues, double zeroTolerance)
    {
        // The dimension count is the length of the diagonal array
        var dimensions = metricMatrixDiagonalValues.Length;
        return DiagonalCore(
            RealVector.Build.DenseOfArray(metricMatrixDiagonalValues),
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance)
        );
    }

    /// <summary>
    /// Creates a diagonal space from an array of diagonal values with the supplied tolerances. The dimension count of
    /// the tolerances is set to the array length.
    /// </summary>
    /// <param name="metricMatrixDiagonalValues">The diagonal entries of M.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    /// <returns>The diagonal Sylvester space.</returns>
    public static SylvesterQuadraticSpace Diagonal(double[] metricMatrixDiagonalValues, NumericalLinearAlgebraTolerances tolerances)
    {
        // The dimension count is the length of the diagonal array
        var dimensions = metricMatrixDiagonalValues.Length;
        return DiagonalCore(
            RealVector.Build.DenseOfArray(metricMatrixDiagonalValues),
            tolerances.SetDimensions(dimensions)
        );
    }

    /// <summary>
    /// Creates a diagonal space from a vector of diagonal values: the signs go to the canonical base and the absolute
    /// values to the squared scales, so M is that diagonal matrix.
    /// </summary>
    /// <param name="metricMatrixDiagonal">The diagonal entries of M.</param>
    /// <returns>The diagonal Sylvester space.</returns>
    public static SylvesterQuadraticSpace Diagonal(RealVector metricMatrixDiagonal) =>
        DiagonalCore(
            metricMatrixDiagonal,
            NumericalLinearAlgebraTolerances.FromDimensions(metricMatrixDiagonal.Count)
        );

    /// <summary>
    /// Creates a diagonal space from a vector of diagonal values, with tolerances built from a single zero tolerance.
    /// </summary>
    /// <param name="metricMatrixDiagonal">The diagonal entries of M.</param>
    /// <param name="zeroTolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The diagonal Sylvester space.</returns>
    public static SylvesterQuadraticSpace Diagonal(RealVector metricMatrixDiagonal, double zeroTolerance)
    {
        // The dimension count is the number of entries of the diagonal vector
        var dimensions = metricMatrixDiagonal.Count;
        return DiagonalCore(
            metricMatrixDiagonal,
            NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance)
        );
    }

    /// <summary>
    /// Creates a diagonal space from a vector of diagonal values with the supplied tolerances. The dimension count of
    /// the tolerances is set to the number of entries.
    /// </summary>
    /// <param name="metricMatrixDiagonal">The diagonal entries of M.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    /// <returns>The diagonal Sylvester space.</returns>
    public static SylvesterQuadraticSpace Diagonal(RealVector metricMatrixDiagonal, NumericalLinearAlgebraTolerances tolerances)
    {
        // The dimension count is the number of entries of the diagonal vector
        var dimensions = metricMatrixDiagonal.Count;
        return DiagonalCore(
            metricMatrixDiagonal,
            tolerances.SetDimensions(dimensions)
        );
    }

    /// <summary>
    /// NEW. Shared body of the Diagonal factories. A canonical space holds only the signs η ∈ {-1, 0, +1}, so the
    /// diagonal d is split into η = sign(d) for the base and s = |d| (1 where d = 0) for the squared scaling vector,
    /// with the identity frame. Then M = diag(s∘η) = diag(d) exactly. When every |dᵢ| is 0 or 1 the scales are all
    /// one and the space is the plain wrapper of the canonical space, as before.
    /// </summary>
    /// <param name="metricMatrixDiagonal">The diagonal entries of M.</param>
    /// <param name="tolerances">The tolerances, already set to the dimension count.</param>
    /// <returns>The diagonal Sylvester space.</returns>
    /// <exception cref="ArgumentException">An entry is NaN or infinite.</exception>
    private static SylvesterQuadraticSpace DiagonalCore(RealVector metricMatrixDiagonal, NumericalLinearAlgebraTolerances tolerances)
    {
        ArgumentNullException.ThrowIfNull(metricMatrixDiagonal);
        ArgumentNullException.ThrowIfNull(tolerances);

        var n = metricMatrixDiagonal.Count;
        var signs = new double[n];
        var squaredScales = new double[n];
        var unitScales = true;

        for (var i = 0; i < n; i++)
        {
            var d = metricMatrixDiagonal[i];

            if (!double.IsFinite(d))
                throw new ArgumentException("Metric diagonal entries must be finite.", nameof(metricMatrixDiagonal));

            signs[i] = Math.Sign(d);
            squaredScales[i] = d == 0.0 ? 1.0 : Math.Abs(d);

            if (!squaredScales[i].IsOne())
                unitScales = false;
        }

        var baseMetricSpace = CanonicalQuadraticSpace.Canonical(signs, tolerances);

        if (unitScales)
            return new SylvesterQuadraticSpace(baseMetricSpace, tolerances);

        return new SylvesterQuadraticSpace(
            baseMetricSpace,
            RealVector.Build.DenseOfArray(squaredScales),
            RealMatrix.Build.DiagonalIdentity(n),
            tolerances
        );
    }

    /// <summary>
    /// Factorises a symmetric metric matrix into a Sylvester space, using tolerances derived from its size.
    /// </summary>
    /// <param name="metricMatrix">The symmetric metric matrix M.</param>
    /// <returns>The Sylvester space with M = Q·diag(s∘η)·Qᵀ.</returns>
    public static SylvesterQuadraticSpace Sylvester(RealMatrix metricMatrix)
    {
        var dimensions = metricMatrix.Size();
        return Sylvester(metricMatrix, NumericalLinearAlgebraTolerances.FromDimensions(dimensions));
    }

    /// <summary>
    /// Factorises a symmetric metric matrix into a Sylvester space, with tolerances derived from a single zero tolerance.
    /// </summary>
    /// <param name="metricMatrix">The symmetric metric matrix M.</param>
    /// <param name="zeroTolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The Sylvester space with M = Q·diag(s∘η)·Qᵀ.</returns>
    public static SylvesterQuadraticSpace Sylvester(RealMatrix metricMatrix, double zeroTolerance)
    {
        var dimensions = metricMatrix.Size();
        return Sylvester(metricMatrix, NumericalLinearAlgebraTolerances.FromDimensions(dimensions, zeroTolerance));
    }

    /// <summary>
    /// Creates a space on the given base with unit scales and the given orthogonal frame, so M = Q·diag(η)·Qᵀ.
    /// Tolerances are those of the base space.
    /// </summary>
    /// <param name="baseMetricSpace">The canonical base space with diagonal metric η.</param>
    /// <param name="orthogonalFrame">The orthogonal frame Q.</param>
    /// <returns>The Sylvester space.</returns>
    public static SylvesterQuadraticSpace Sylvester(CanonicalQuadraticSpace baseMetricSpace, RealMatrix orthogonalFrame) =>
        new SylvesterQuadraticSpace(baseMetricSpace, orthogonalFrame);

    /// <summary>
    /// Creates a space on the given base with the given squared scales and orthogonal frame, with tolerances built from
    /// a single zero tolerance.
    /// </summary>
    /// <param name="baseMetricSpace">The canonical base space with diagonal metric η.</param>
    /// <param name="squaredScalingVector">The squared scales s, all strictly positive.</param>
    /// <param name="orthogonalFrame">The orthogonal frame Q.</param>
    /// <param name="zeroTolerance">The zero tolerance used to derive the full set of tolerances.</param>
    /// <returns>The Sylvester space with M = Q·diag(s∘η)·Qᵀ.</returns>
    public static SylvesterQuadraticSpace Sylvester(CanonicalQuadraticSpace baseMetricSpace, RealVector squaredScalingVector, RealMatrix orthogonalFrame, double zeroTolerance) =>
        new SylvesterQuadraticSpace(baseMetricSpace, squaredScalingVector, orthogonalFrame,
            NumericalLinearAlgebraTolerances.FromDimensions(baseMetricSpace.Dimensions, zeroTolerance));

    /// <summary>
    /// Creates a space on the given base with the given squared scales, orthogonal frame and tolerances.
    /// </summary>
    /// <param name="baseMetricSpace">The canonical base space with diagonal metric η.</param>
    /// <param name="squaredScalingVector">The squared scales s, all strictly positive.</param>
    /// <param name="orthogonalFrame">The orthogonal frame Q.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    /// <returns>The Sylvester space with M = Q·diag(s∘η)·Qᵀ.</returns>
    public static SylvesterQuadraticSpace Sylvester(CanonicalQuadraticSpace baseMetricSpace, RealVector squaredScalingVector, RealMatrix orthogonalFrame, NumericalLinearAlgebraTolerances tolerances) =>
        new SylvesterQuadraticSpace(baseMetricSpace, squaredScalingVector, orthogonalFrame,
            tolerances.SetDimensions(baseMetricSpace.Dimensions));

    /// <summary>
    /// Factorises a symmetric metric matrix M as Q·diag(s∘η)·Qᵀ using its spectral decomposition. Eigenvalues whose
    /// magnitude is at most the zero tolerance times the largest eigenvalue magnitude are set to zero. Each eigenvalue λ
    /// gives a base sign η = sign(λ) and a squared scale s = |λ|, with η = 0 and s = 1 for a zero eigenvalue. The
    /// eigenvector matrix is the frame Q; if it is not orthogonal within the zero tolerance, it is rebuilt block by
    /// block as described in the step comments.
    /// </summary>
    /// <param name="metricMatrix">The symmetric metric matrix M.</param>
    /// <param name="tolerances">The tolerances to use; their dimension count is set to the matrix size.</param>
    /// <returns>The Sylvester space with M = Q·diag(s∘η)·Qᵀ.</returns>
    /// Throws ArgumentNullException when metricMatrix is null.
    /// Throws InvalidOperationException when the spectral decomposition gives a non-finite eigenvalue.
    public static SylvesterQuadraticSpace Sylvester(RealMatrix metricMatrix, NumericalLinearAlgebraTolerances tolerances)
    {
        ArgumentNullException.ThrowIfNull(metricMatrix);

        // Set the tolerances to the size of the matrix
        var dimensions = metricMatrix.Size();
        tolerances = tolerances.SetDimensions(dimensions);

        // Check in debug builds that M is a valid symmetric metric matrix
        Debug.Assert(metricMatrix.IsValidSymmetricBilinearSpaceMetricMatrix(false, tolerances));
        Debug.Assert(metricMatrix.IsNearSymmetric(tolerances.Zero));

        // Symmetrise a copy of M exactly before the decomposition
        var symmetricMatrix = metricMatrix.Clone();
        symmetricMatrix.EnforceSymmetryInPlace();

        // Spectral decomposition: columns of the eigenvector matrix are the candidate frame, and eigenvalues are real
        var evd = symmetricMatrix.Evd(Symmetricity.Symmetric);
        var orthogonalFrame = evd.EigenVectors;
        var eigenValues = evd.EigenValues.Real();

        // Find the largest eigenvalue magnitude, which sets the scale of the zero threshold
        var maxAbsEigenvalue = 0.0;
        for (var i = 0; i < eigenValues.Count; i++)
            maxAbsEigenvalue = Math.Max(maxAbsEigenvalue, Math.Abs(eigenValues[i]));

        if (!double.IsFinite(maxAbsEigenvalue))
            throw new InvalidOperationException("Spectral decomposition produced non-finite eigenvalues.");

        // Treat eigenvalues at or below the relative threshold as exact zeros
        var eigenvalueZeroThreshold = tolerances.Zero * maxAbsEigenvalue;

        for (var i = 0; i < eigenValues.Count; i++)
        {
            if (Math.Abs(eigenValues[i]) <= eigenvalueZeroThreshold)
                eigenValues[i] = 0.0;
        }

        // Repair the frame only when it is not orthogonal within the zero tolerance
        if (!orthogonalFrame.IsSquareOrthogonal(tolerances.Zero))
        {
            var n = orthogonalFrame.RowCount;
            var newQ = DenseMatrix.Build.Dense(n, n);
            var i = 0;

            // Walk through the eigenvalues in blocks of values that agree within the threshold
            while (i < n)
            {
                var j = i + 1;
                while (j < n && Math.Abs(eigenValues[j] - eigenValues[i]) <= eigenvalueZeroThreshold) j++;

                var blockSize = j - i;
                if (blockSize == 1)
                {
                    // A single eigenvector is only normalised, in the 2-norm
                    newQ.SetColumn(i, orthogonalFrame.Column(i).Normalize(2.0));
                }
                else
                {
                    // A repeated eigenvalue: replace the block by an orthonormal basis of its span, from a QR factorisation
                    var block = orthogonalFrame.SubMatrix(0, n, i, blockSize);
                    var qr = block.QR();
                    newQ.SetSubMatrix(0, n, i, blockSize, qr.Q.SubMatrix(0, n, 0, blockSize));
                }
                i = j;
            }

            orthogonalFrame = newQ;

            // Sign normalisation, applied only after a repair: flip each column so that its largest-magnitude entry is non-negative
            for (var j = 0; j < orthogonalFrame.ColumnCount; j++)
            {
                var maxRow = 0;
                var maxAbs = 0.0;
                for (var r = 0; r < n; r++)
                {
                    var absVal = Math.Abs(orthogonalFrame[r, j]);
                    if (absVal > maxAbs)
                    {
                        maxAbs = absVal;
                        maxRow = r;
                    }
                }

                if (orthogonalFrame[maxRow, j] < 0)
                {
                    for (var r = 0; r < n; r++)
                        orthogonalFrame[r, j] = -orthogonalFrame[r, j];
                }
            }
        }

        // Split each eigenvalue into its base sign η and its squared scale s
        var signatureVector = eigenValues.Map(x => x == 0.0 ? 0d : Math.Sign(x));
        var squaredScalingVector = eigenValues.Map(x => x == 0.0 ? 1d : Math.Abs(x));

        // Build the canonical base from the signs and the Sylvester space from the base, the scales and the frame
        var baseDiagonalSpace = CanonicalQuadraticSpace.Canonical(signatureVector, tolerances);

        return new SylvesterQuadraticSpace(baseDiagonalSpace, squaredScalingVector, orthogonalFrame, tolerances);
    }

    /// <summary>
    /// Cached result of IsDiagonal; null until it is first computed.
    /// </summary>
    private bool? _isDiagonal;

    /// <summary>
    /// Cached result of IsUnitScaling; null until it is first computed.
    /// </summary>
    private bool? _isUnitScaling;

    /// <summary>
    /// Cached coordinate transform returned by GetMetricCoordinateTransform; null when not available.
    /// </summary>
    private RealMatrix? _metricCoordinateTransform;

    /// <summary>
    /// True once the coordinate transform has been computed and cached, so it is not computed again.
    /// </summary>
    private bool _metricCoordinateTransformComputed;

    /// <summary>
    /// The map T = diag(√s)·Qᵀ from user coordinates to base coordinates.
    /// </summary>
    private readonly RealMatrix _mapToBaseSpace;

    /// <summary>
    /// The inverse map T⁻¹ = Q·diag(1/√s) from base coordinates back to user coordinates.
    /// </summary>
    private readonly RealMatrix _mapFromBaseSpace;

    /// <summary>
    /// The transpose Tᵀ, used when bilinear forms and bivectors are mapped between coordinate systems.
    /// </summary>
    private readonly RealMatrix _mapToBaseSpaceTranspose;

    /// <summary>
    /// The transpose (T⁻¹)ᵀ, used when bilinear forms and bivectors are mapped between coordinate systems.
    /// </summary>
    private readonly RealMatrix _mapFromBaseSpaceTranspose;

    /// <summary>
    /// The flat backing array of the metric matrix M, read directly by the numerical kernels that multiply by M.
    /// </summary>
    private readonly double[] _metricValues;

    /// <summary>
    /// Cached flag that is true once CanonicalDiagonalPattern has been computed.
    /// </summary>
    private bool _canonicalPatternComputed;

    /// <summary>
    /// Returns the signs of the diagonal of M, read in the user's coordinates, when M is diagonal and each diagonal
    /// entry is within tolerance of +1, −1 or 0. Returns null otherwise.
    /// </summary>
    private int[]? CanonicalDiagonalPattern
    {
        get
        {
            // Return the cached result once it has been computed
            if (_canonicalPatternComputed) return field;

            // Classify each diagonal entry as +1, −1 or 0 within a tolerance; any other value rules the pattern out
            int[]? pattern = null;
            if (IsDiagonal)
            {
                var n = Dimensions;
                var tol = Tolerances.Zero * Math.Max(1.0, n);
                pattern = new int[n];

                for (var i = 0; i < n; i++)
                {
                    var d = MetricMatrix[i, i];
                    if (Math.Abs(d - 1.0) <= tol) pattern[i] = 1;
                    else if (Math.Abs(d + 1.0) <= tol) pattern[i] = -1;
                    else if (Math.Abs(d) <= tol) pattern[i] = 0;
                    else { pattern = null; break; }
                }
            }

            field = pattern;
            _canonicalPatternComputed = true;
            return pattern;
        }
    }

    /// <summary>
    /// The orthogonal frame Q of this space, whose columns are the base directions in user coordinates.
    /// </summary>
    internal RealMatrix OrthogonalFrame { get; }

    /// <summary>
    /// The squared scales s, one per base direction. Every entry is strictly positive and finite.
    /// </summary>
    internal RealVector SquaredScalingVector { get; }

    /// <summary>
    /// The metric matrix M = Q·diag(s∘η)·Qᵀ, computed in the constructor.
    /// </summary>
    protected internal override RealMatrix MetricMatrix { get; }

    /// <summary>
    /// The Moore–Penrose pseudo-inverse M⁺ = Q·diag(η/s)·Qᵀ, computed in the constructor. Where η is zero the
    /// corresponding entry is zero.
    /// </summary>
    protected internal override RealMatrix MetricMatrixInverse { get; }

    /// <summary>
    /// The canonical base space whose diagonal metric η is the signature of this space.
    /// </summary>
    public CanonicalQuadraticSpace BaseMetricSpace { get; }

    /// <summary>
    /// Gets the kind of metric matrix: always symmetric for a Sylvester space.
    /// </summary>
    public override QuadraticSpaceMetricMatrixKind MetricMatrixKind => QuadraticSpaceMetricMatrixKind.Symmetric;

    /// <summary>
    /// True when every squared scale is within the zero tolerance of 1. The result is computed once and cached.
    /// </summary>
    public bool IsUnitScaling => _isUnitScaling ??= IsUnitScalingCore();

    /// <summary>
    /// True when the metric is positive definite. This is inherited from the base space, because M is congruent to η
    /// through the invertible map T and so has the same definiteness.
    /// </summary>
    public override bool IsPositiveDefinite => BaseMetricSpace.IsPositiveDefinite;

    /// <summary>
    /// True when the metric is negative definite. This is inherited from the base space, since M and η are congruent.
    /// </summary>
    public override bool IsNegativeDefinite => BaseMetricSpace.IsNegativeDefinite;

    /// <summary>
    /// True when the metric is definite. This is inherited from the base space, since M and η are congruent.
    /// </summary>
    public override bool IsDefinite => BaseMetricSpace.IsDefinite;

    /// <summary>
    /// True when the base space is Euclidean and every squared scale is 1, so that M = I.
    /// </summary>
    public override bool IsEuclidean => BaseMetricSpace.IsEuclidean && IsUnitScaling;

    /// <summary>
    /// The determinant of M. It is the base determinant times the product of the squared scales, the product being
    /// taken through logarithms.
    /// </summary>
    public override DeterminantData MetricMatrixDeterminant
        => BaseMetricSpace.MetricMatrixDeterminant.Times(SquaredScalingVector.GetProductViaLog());

    /// <summary>
    /// True when the canonical diagonal pattern of M has its last entry equal to zero and every other entry equal to
    /// +1, read from the metric matrix in user coordinates.
    /// </summary>
    public override bool IsGalilean
    {
        get
        {
            var pattern = CanonicalDiagonalPattern;
            return pattern is { Length: > 0 } && pattern[^1] == 0 && IsPrefixAllPositive(pattern);
        }
    }

    /// <summary>
    /// True when the canonical pattern of M has its last diagonal entry equal to −1 and every other entry equal to +1,
    /// read from the metric matrix in user coordinates.
    /// </summary>
    public override bool IsMinkowski
    {
        get
        {
            var pattern = CanonicalDiagonalPattern;
            return pattern is { Length: > 0 } && pattern[^1] == -1 && IsPrefixAllPositive(pattern);
        }
    }

    /// <summary>
    /// True when the base space is non-degenerate. This is basis independent, as for the other space kinds, and is
    /// inherited from the base space.
    /// </summary>
    public override bool IsPseudoEuclidean
        => BaseMetricSpace.IsPseudoEuclidean;

    /// <summary>
    /// True when M is diagonal with entries in {−1, 0, +1} in the user's coordinates, that is, when
    /// CanonicalDiagonalPattern is not null.
    /// </summary>
    public override bool IsCanonical
        => CanonicalDiagonalPattern is not null;

    /// <summary>
    /// True when M is diagonal in the user's coordinates. The result is computed once and cached.
    /// </summary>
    public override bool IsDiagonal => _isDiagonal ??= ComputeIsDiagonal();

    /// <summary>
    /// Creates a space on the given base with unit scales and the identity frame, using the base's tolerances.
    /// </summary>
    /// <param name="baseMetricSpace">The canonical base space.</param>
    private SylvesterQuadraticSpace(CanonicalQuadraticSpace baseMetricSpace)
        : this(baseMetricSpace, RealVector.Build.Dense(baseMetricSpace.Dimensions, 1d), RealMatrix.Build.DiagonalIdentity(baseMetricSpace.Dimensions), baseMetricSpace.Tolerances) { }

    /// <summary>
    /// Creates a space on the given base with unit scales and the identity frame, using the supplied tolerances.
    /// </summary>
    /// <param name="baseMetricSpace">The canonical base space.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    private SylvesterQuadraticSpace(CanonicalQuadraticSpace baseMetricSpace, NumericalLinearAlgebraTolerances tolerances)
        : this(baseMetricSpace, RealVector.Build.Dense(baseMetricSpace.Dimensions, 1d), RealMatrix.Build.DiagonalIdentity(baseMetricSpace.Dimensions), tolerances) { }

    /// <summary>
    /// Creates a space on the given base with unit scales and the given orthogonal frame, using the base's tolerances.
    /// </summary>
    /// <param name="baseMetricSpace">The canonical base space.</param>
    /// <param name="orthogonalFrame">The orthogonal frame Q.</param>
    private SylvesterQuadraticSpace(CanonicalQuadraticSpace baseMetricSpace, RealMatrix orthogonalFrame)
        : this(baseMetricSpace, RealVector.Build.Dense(baseMetricSpace.Dimensions, 1d), orthogonalFrame, baseMetricSpace.Tolerances) { }

    /// <summary>
    /// Builds a Sylvester space from a base space, squared scales s, an orthogonal frame Q and tolerances. It computes
    /// T = diag(√s)·Qᵀ and T⁻¹, then M = Q·diag(s∘η)·Qᵀ and its pseudo-inverse M⁺ = Q·diag(η/s)·Qᵀ by symmetric
    /// congruence, where η is the diagonal of the base metric. Where η is zero, M⁺ has a zero entry.
    /// </summary>
    /// <param name="baseMetricSpace">The canonical base space with diagonal metric η.</param>
    /// <param name="squaredScalingVector">The squared scales s; every entry must be finite and strictly positive.</param>
    /// <param name="orthogonalFrame">The orthogonal frame Q, of the same dimension as the base.</param>
    /// <param name="tolerances">The tolerances to use.</param>
    /// Throws ArgumentNullException when a reference argument is null.
    /// Throws ArgumentException when a dimension differs, Q is not orthogonal, or a scale is not finite and strictly positive.
    private SylvesterQuadraticSpace(CanonicalQuadraticSpace baseMetricSpace, RealVector squaredScalingVector, RealMatrix orthogonalFrame, NumericalLinearAlgebraTolerances tolerances)
        : base(baseMetricSpace.Dimensions, tolerances)
    {
        // Check the arguments: null references, dimensions, orthogonality of Q, and positivity of the scales
        ArgumentNullException.ThrowIfNull(baseMetricSpace);
        ArgumentNullException.ThrowIfNull(squaredScalingVector);
        ArgumentNullException.ThrowIfNull(orthogonalFrame);

        if (orthogonalFrame.Size() != baseMetricSpace.Dimensions)
            throw new ArgumentException("orthogonalFrame must be the same dimension as base metric space");
        if (!orthogonalFrame.IsSquareOrthogonal(tolerances.Zero))
            throw new ArgumentException("orthogonalFrame must be an orthogonal matrix");
        if (squaredScalingVector.Count != baseMetricSpace.Dimensions)
            throw new ArgumentException("squaredScalingVector must be the same dimension as base metric space");
        if (squaredScalingVector.Any(s => !(s > 0d) || !double.IsFinite(s)))
            throw new ArgumentException("elements of squaredScalingVector must be finite and strictly positive");

        // Store the base space, the scales and the frame
        BaseMetricSpace = baseMetricSpace;
        SquaredScalingVector = squaredScalingVector;
        OrthogonalFrame = orthogonalFrame;

        // Form T = diag(√s)·Qᵀ and its transpose
        var sVector = squaredScalingVector.Map(Math.Sqrt);
        _mapToBaseSpace = RealMatrix.Build.DiagonalOfDiagonalVector(sVector) * orthogonalFrame.Transpose();
        _mapToBaseSpaceTranspose = _mapToBaseSpace.Transpose();

        // Form T⁻¹ = Q·diag(1/√s) and its transpose
        var sInvVector = sVector.Map(s => 1d / s);
        _mapFromBaseSpace = orthogonalFrame * RealMatrix.Build.DiagonalOfDiagonalVector(sInvVector);
        _mapFromBaseSpaceTranspose = _mapFromBaseSpace.Transpose();

        // Read the base signature η and the scales as flat arrays
        var n = baseMetricSpace.Dimensions;
        var q = QuadraticSpacesUtils.ColumnMajorValuesOf(orthogonalFrame);
        var s = squaredScalingVector.ToArray();
        var eta = baseMetricSpace.Eta;

        // Diagonal of M as s∘η, and diagonal of M⁺ as η/s (zero where η is zero)
        var metricDiagonal = new double[n];
        var inverseDiagonal = new double[n];
        for (var k = 0; k < n; k++)
        {
            metricDiagonal[k] = s[k] * eta[k];
            inverseDiagonal[k] = eta[k] == 0d ? 0d : eta[k] / s[k];
        }

        // Form M = Q·diag(s∘η)·Qᵀ and M⁺ = Q·diag(η/s)·Qᵀ by symmetric congruence, and keep the flat values of M
        var metric = QuadraticSpacesUtils.SymmetricCongruence(q, n, metricDiagonal);
        MetricMatrix = metric;
        MetricMatrixInverse = QuadraticSpacesUtils.SymmetricCongruence(q, n, inverseDiagonal);
        _metricValues = metric.Values;

        // In debug builds, check that the result is a valid metric
        Debug.Assert(IsValid());
    }

    /// <summary>
    /// Tests each squared scale for closeness to 1 within the zero tolerance, and stops at the first failure.
    /// </summary>
    /// <returns>True when all squared scales are within tolerance of 1; otherwise false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsUnitScalingCore()
    {
        // Read the squared scales as an array, copying only if no array is available
        var arr = SquaredScalingVector.AsArray() ?? SquaredScalingVector.ToArray();
        for (var i = 0; i < arr.Length; i++)
        {
            if (Math.Abs(arr[i] - 1d) > Tolerances.Zero) return false;
        }
        return true;
    }

    /// <summary>
    /// Tests whether M is diagonal. The frame being the identity implies this. Otherwise every off-diagonal entry must be
    /// within the zero tolerance of the largest entry magnitude.
    /// </summary>
    /// <returns>True when M is diagonal within tolerance.</returns>
    private bool ComputeIsDiagonal()
    {
        // The identity frame gives a diagonal M directly
        if (OrthogonalFrame.IsNearIdentity(Tolerances.Zero)) return true;

        // Find the largest entry magnitude, which sets the relative threshold
        var m = MetricMatrix;
        var n = Dimensions;

        var maxAbs = 0.0;
        for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
                maxAbs = Math.Max(maxAbs, Math.Abs(m[i, j]));

        // Any off-diagonal entry above the threshold means M is not diagonal
        var tol = Tolerances.Zero * maxAbs;
        for (var j = 0; j < n; j++)
        {
            for (var i = 0; i < n; i++)
            {
                if (i != j && Math.Abs(m[i, j]) > tol) return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Converts a similitude built in base coordinates into this space. Its reflection normals are mapped to user
    /// coordinates by T⁻¹, and its scale is kept.
    /// </summary>
    /// <param name="canonSimilitude">The similitude in the base space.</param>
    /// <returns>The equivalent similitude in this space.</returns>
    private SylvesterSimilitude FromBaseSimilitude(CanonicalSimilitude canonSimilitude)
    {
        // Read the reflection normals in base coordinates
        var canonNormals = canonSimilitude.ReflectionVectorsMatrix;

        // With no reflections the similitude is a pure scalar, so return the identity with that scale
        if (canonNormals.ColumnCount == 0)
            return IdentitySimilitude(canonSimilitude.ScalingFactor);

        // Map the normals to user coordinates by T⁻¹ and keep the scale
        return new SylvesterSimilitude(this, _mapFromBaseSpace * canonNormals, canonSimilitude.ScalingFactor);
    }

    /// <summary>
    /// Returns the coordinate transform of this space: the base space's transform composed with T. The result is cached
    /// after the first call. It is null when the base space has no transform.
    /// </summary>
    /// <returns>The composed transform, or null.</returns>
    protected internal override RealMatrix? GetMetricCoordinateTransform()
    {
        // Return the cached result once it has been computed
        if (_metricCoordinateTransformComputed) return _metricCoordinateTransform;

        // Compose the base transform with T, if the base provides one
        var diagTransform = BaseMetricSpace.GetMetricCoordinateTransform();
        if (diagTransform != null)
        {
            _metricCoordinateTransform = diagTransform * _mapToBaseSpace;
        }
        _metricCoordinateTransformComputed = true;
        return _metricCoordinateTransform;
    }

    /// <summary>
    /// Tests whether an isometry lies in the image of the exponential map, by testing the conjugated isometry
    /// T·A·T⁻¹ in the base space.
    /// </summary>
    /// <param name="isometry">The isometry A in user coordinates.</param>
    /// <returns>True when the base space reports that T·A·T⁻¹ is in the exponential image.</returns>
    protected internal override bool IsIsometryInExpImage(RealMatrix isometry)
        => BaseMetricSpace.IsIsometryInExpImage(MapOperatorToBaseSpace(isometry));

    /// <summary>
    /// Computes the exponential of an isometry generator L as exp(L) = T⁻¹·exp(T·L·T⁻¹)·T, using the base space's exponential
    /// of the conjugated generator.
    /// </summary>
    /// <param name="generator">The metric-skew generator L in user coordinates.</param>
    /// <returns>The isometry exp(L) in user coordinates.</returns>
    protected internal override RealMatrix ExpOfIsometryGeneratorCore(RealMatrix generator)
    {
        ArgumentNullException.ThrowIfNull(generator);

        // Conjugate into base coordinates, exponentiate there, and conjugate back
        return MapOperatorFromBaseSpace(
            BaseMetricSpace.ExpOfGeneratorCore(MapOperatorToBaseSpace(generator))
        );
    }

    /// <summary>
    /// Checks that the base space is valid and that M is a valid symmetric metric matrix under the tolerances.
    /// </summary>
    /// <returns>True when both checks pass.</returns>
    public sealed override bool IsValid()
        => BaseMetricSpace.IsValid() && MetricMatrix.IsValidSymmetricBilinearSpaceMetricMatrix(false, Tolerances);

    /// <summary>
    /// Tests whether another space has the same metric matrix, up to a relative tolerance.
    /// </summary>
    /// <param name="metric">The space to compare with.</param>
    /// <returns>True when the dimensions agree and every entry of M differs by at most the equivalence tolerance times the larger of 1 and the largest entry magnitude.</returns>
    public override bool IsSameMetric(SylvesterQuadraticSpace metric)
    {
        if (ReferenceEquals(this, metric)) return true;
        if (Dimensions != metric.Dimensions) return false;

        var a = MetricMatrix;
        var b = metric.MetricMatrix;
        var n = Dimensions;

        // Track the largest absolute difference and the largest absolute entry
        var maxDiff = 0.0;
        var maxAbs = 0.0;

        // Fast path: both matrices are dense, so compare their flat value arrays
        if (a is DenseMatrix da && b is DenseMatrix db)
        {
            var va = da.Values;
            var vb = db.Values;
            for (var i = 0; i < va.Length; i++)
            {
                maxDiff = Math.Max(maxDiff, Math.Abs(va[i] - vb[i]));
                maxAbs = Math.Max(maxAbs, Math.Max(Math.Abs(va[i]), Math.Abs(vb[i])));
            }
        }
        else
        {
            // General path: compare entry by entry through the indexer
            for (var j = 0; j < n; j++)
            {
                for (var i = 0; i < n; i++)
                {
                    var x = a[i, j];
                    var y = b[i, j];
                    maxDiff = Math.Max(maxDiff, Math.Abs(x - y));
                    maxAbs = Math.Max(maxAbs, Math.Max(Math.Abs(x), Math.Abs(y)));
                }
            }
        }

        // Relative comparison, with the scale floored at 1 so that small matrices use an absolute bound
        return maxDiff <= Tolerances.Equivalence * Math.Max(1.0, maxAbs);
    }

    /// <summary>
    /// Returns the entry M[i, j] of the metric matrix.
    /// </summary>
    /// <param name="i">The row index.</param>
    /// <param name="j">The column index.</param>
    /// <returns>The entry at row i and column j.</returns>
    public override double MetricMatrixItem(int i, int j) => MetricMatrix[i, j];

    /// <summary>
    /// Returns the diagonal entry M[i, i] of the metric matrix.
    /// </summary>
    /// <param name="i">The index of the diagonal entry.</param>
    /// <returns>The diagonal entry M[i, i].</returns>
    public override double MetricMatrixDiagonalItem(int i) => MetricMatrix[i, i];

    /// <summary>
    /// Returns the diagonal of the metric matrix as a vector.
    /// </summary>
    /// <returns>The diagonal entries of M.</returns>
    public override RealVector GetMetricMatrixDiagonal() => MetricMatrix.Diagonal();

    /// <summary>
    /// Computes the metric-weighted vector M·v, using the flat metric values and the symmetric multiply kernel.
    /// </summary>
    /// <param name="vector">The vector v, which must have the same dimension as the space.</param>
    /// <returns>A new dense vector equal to M·v.</returns>
    /// Throws ArgumentNullException when vector is null.
    /// Throws ArgumentException when the length of vector differs from the dimension.
    public override RealVector GetMetricWeightedVector(RealVector vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        // Check that the vector has the dimension of the space
        var n = Dimensions;
        if (vector.Count != n)
            throw new ArgumentException("Vector dimension mismatch.", nameof(vector));

        // Multiply the metric values by v into a fresh result array
        var result = new double[n];
        QuadraticSpacesUtils.SymmetricMultiply(_metricValues, n, QuadraticSpacesUtils.ValuesOf(vector), result);
        return new DenseVector(result);
    }

    /// <summary>
    /// Computes the metric-weighted columns M·X, applying M to each column of X in turn.
    /// </summary>
    /// <param name="columnVectorMatrix">A matrix X whose columns are vectors of the space.</param>
    /// <returns>A new matrix whose columns are M times the corresponding columns of X.</returns>
    /// Throws ArgumentNullException when columnVectorMatrix is null.
    /// Throws ArgumentException when the row count of X differs from the dimension.
    public override RealMatrix GetMetricWeightedColumnVectors(RealMatrix columnVectorMatrix)
    {
        ArgumentNullException.ThrowIfNull(columnVectorMatrix);

        // Check that the rows of X match the dimension of the space
        var n = Dimensions;
        if (columnVectorMatrix.RowCount != n)
            throw new ArgumentException($"Matrix row count ({columnVectorMatrix.RowCount}) must match metric dimensions ({n}).");

        // Lay out X and the result as flat column-major arrays
        var k = columnVectorMatrix.ColumnCount;
        var x = QuadraticSpacesUtils.ColumnMajorValuesOf(columnVectorMatrix);
        var result = new DenseMatrix(n, k);
        var values = result.Values;

        // Multiply M into each column block in turn
        for (var c = 0; c < k; c++)
            QuadraticSpacesUtils.SymmetricMultiply(_metricValues, n, x.AsSpan(c * n, n), values.AsSpan(c * n, n));

        return result;
    }

    /// <summary>
    /// Returns the squared norm ⟨v, v⟩ = vᵀMv of a vector.
    /// </summary>
    /// <param name="v">The vector v.</param>
    /// <returns>The squared norm of v, which is zero when v is null (isotropic).</returns>
    public override double NormSquared(RealVector v)
        => InnerProduct(v, v);

    /// <summary>
    /// Returns the inner product ⟨u, v⟩ = uᵀ·(M·v), computed with the shared kernel.
    /// </summary>
    /// <param name="u">The first vector.</param>
    /// <param name="v">The second vector.</param>
    /// <returns>The value of uᵀMv.</returns>
    /// Throws ArgumentNullException when u or v is null.
    /// Throws ArgumentException when either vector's length differs from the dimension.
    public override double InnerProduct(RealVector u, RealVector v)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        // Check that both vectors have the dimension of the space
        var n = Dimensions;
        if (u.Count != n || v.Count != n)
            throw new ArgumentException("Vector dimension mismatch.");

        // Compute M·v in a stack buffer when it is small, otherwise on the heap
        Span<double> mv = n <= QuadraticSpacesUtils.StackAllocThreshold ? stackalloc double[n] : new double[n];
        QuadraticSpacesUtils.SymmetricMultiply(_metricValues, n, QuadraticSpacesUtils.ValuesOf(v), mv);

        // Take the dot product of u with M·v
        return QuadraticSpacesUtils.Dot(QuadraticSpacesUtils.ValuesOf(u), mv);
    }

    /// <summary>
    /// Returns the squared distance between two points, ‖u − v‖² = wᵀMw with w = u − v.
    /// </summary>
    /// <param name="u">The first point.</param>
    /// <param name="v">The second point.</param>
    /// <returns>The squared distance measured with M.</returns>
    /// Throws ArgumentNullException when u or v is null.
    /// Throws ArgumentException when either vector's length differs from the dimension.
    public override double DistanceSquared(RealVector u, RealVector v)
    {
        ArgumentNullException.ThrowIfNull(u);
        ArgumentNullException.ThrowIfNull(v);

        // Check that both vectors have the dimension of the space
        var n = Dimensions;
        if (u.Count != n || v.Count != n)
            throw new ArgumentException("Vector dimension mismatch.");

        // Form the difference w = u − v
        var w = new double[n];
        QuadraticSpacesUtils.Difference(QuadraticSpacesUtils.ValuesOf(u), QuadraticSpacesUtils.ValuesOf(v), w);

        // Compute M·w, in a stack buffer when it is small
        Span<double> mw = n <= QuadraticSpacesUtils.StackAllocThreshold ? stackalloc double[n] : new double[n];
        QuadraticSpacesUtils.SymmetricMultiply(_metricValues, n, w, mw);

        // Return wᵀ·(M·w)
        return QuadraticSpacesUtils.Dot(w, mw);
    }

    /// <summary>
    /// Maps a vector from user coordinates to base coordinates: T·v.
    /// </summary>
    /// <param name="v">A vector in user coordinates.</param>
    /// <returns>The vector T·v in base coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector MapVectorToBaseSpace(RealVector v) => _mapToBaseSpace * v;

    /// <summary>
    /// Maps a vector from base coordinates to user coordinates: T⁻¹·v.
    /// </summary>
    /// <param name="v">A vector in base coordinates.</param>
    /// <returns>The vector T⁻¹·v in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector MapVectorFromBaseSpace(RealVector v) => _mapFromBaseSpace * v;

    /// <summary>
    /// Maps each column of a matrix from user coordinates to base coordinates: T·V.
    /// </summary>
    /// <param name="v">A matrix whose columns are vectors in user coordinates.</param>
    /// <returns>The matrix T·V whose columns are in base coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapColumnVectorsToBaseSpace(RealMatrix v) => _mapToBaseSpace * v;

    /// <summary>
    /// Maps each column of a matrix from base coordinates to user coordinates: T⁻¹·V.
    /// </summary>
    /// <param name="v">A matrix whose columns are vectors in base coordinates.</param>
    /// <returns>The matrix T⁻¹·V whose columns are in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapColumnVectorsFromBaseSpace(RealMatrix v) => _mapFromBaseSpace * v;

    /// <summary>
    /// Conjugates a linear operator from user coordinates into base coordinates: T·m·T⁻¹.
    /// </summary>
    /// <param name="m">A linear operator in user coordinates.</param>
    /// <returns>The operator T·m·T⁻¹ in base coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapOperatorToBaseSpace(RealMatrix m) => _mapToBaseSpace * m * _mapFromBaseSpace;

    /// <summary>
    /// Conjugates a linear operator from base coordinates into user coordinates: T⁻¹·m·T.
    /// </summary>
    /// <param name="m">A linear operator in base coordinates.</param>
    /// <returns>The operator T⁻¹·m·T in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapOperatorFromBaseSpace(RealMatrix m) => _mapFromBaseSpace * m * _mapToBaseSpace;

    /// <summary>
    /// Maps a bilinear form from user coordinates into base coordinates: (T⁻¹)ᵀ·m·T⁻¹.
    /// </summary>
    /// <param name="m">A bilinear form matrix in user coordinates.</param>
    /// <returns>The bilinear form matrix in base coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapBilinearFormToBaseSpace(RealMatrix m) => _mapFromBaseSpaceTranspose * m * _mapFromBaseSpace;

    /// <summary>
    /// Maps a bilinear form from base coordinates into user coordinates: Tᵀ·m·T.
    /// </summary>
    /// <param name="m">A bilinear form matrix in base coordinates.</param>
    /// <returns>The bilinear form matrix in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapBilinearFormFromBaseSpace(RealMatrix m) => _mapToBaseSpaceTranspose * m * _mapToBaseSpace;

    /// <summary>
    /// Maps a bivector coefficient matrix from user coordinates into base coordinates: T·b·Tᵀ.
    /// </summary>
    /// <param name="b">A bivector coefficient matrix in user coordinates.</param>
    /// <returns>The bivector coefficient matrix T·b·Tᵀ in base coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapBivectorToBaseSpace(RealMatrix b) => _mapToBaseSpace * b * _mapToBaseSpaceTranspose;

    /// <summary>
    /// Maps a bivector coefficient matrix from base coordinates into user coordinates: T⁻¹·b·(T⁻¹)ᵀ.
    /// </summary>
    /// <param name="b">A bivector coefficient matrix in base coordinates.</param>
    /// <returns>The bivector coefficient matrix T⁻¹·b·(T⁻¹)ᵀ in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapBivectorFromBaseSpace(RealMatrix b) => _mapFromBaseSpace * b * _mapFromBaseSpaceTranspose;

    /// <summary>
    /// Maps a vector to the diagonal (base) coordinates. Same as MapVectorToBaseSpace.
    /// </summary>
    /// <param name="v">A vector in user coordinates.</param>
    /// <returns>The vector in base coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector MapToDiagonal(RealVector v) => MapVectorToBaseSpace(v);

    /// <summary>
    /// Maps the columns of a matrix to the diagonal (base) coordinates. Same as MapColumnVectorsToBaseSpace.
    /// </summary>
    /// <param name="m">A matrix whose columns are vectors in user coordinates.</param>
    /// <returns>The matrix whose columns are in base coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapToDiagonal(RealMatrix m) => MapColumnVectorsToBaseSpace(m);

    /// <summary>
    /// Maps a vector from the diagonal (base) coordinates back to user coordinates. Same as MapVectorFromBaseSpace.
    /// </summary>
    /// <param name="v">A vector in base coordinates.</param>
    /// <returns>The vector in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector MapFromDiagonal(RealVector v) => MapVectorFromBaseSpace(v);

    /// <summary>
    /// Maps the columns of a matrix from the diagonal (base) coordinates back to user coordinates. Same as
    /// MapColumnVectorsFromBaseSpace.
    /// </summary>
    /// <param name="m">A matrix whose columns are vectors in base coordinates.</param>
    /// <returns>The matrix whose columns are in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix MapFromDiagonal(RealMatrix m) => MapColumnVectorsFromBaseSpace(m);

    /// <summary>
    /// Creates the scalar subspace with an empty basis and the given weight.
    /// </summary>
    /// <param name="weight">The weight of the subspace.</param>
    /// <returns>The scalar subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override SylvesterSubspace Scalar(double weight = 1) =>
        new SylvesterSubspace(this, RealMatrix.Build.Dense(Dimensions, 0), weight, true);

    /// <summary>
    /// Creates the pseudoscalar subspace, whose basis is the identity matrix and so spans the whole space.
    /// </summary>
    /// <param name="weight">The weight of the subspace.</param>
    /// <returns>The pseudoscalar subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override SylvesterSubspace Pseudoscalar(double weight = 1) =>
        new SylvesterSubspace(this, DenseMatrix.CreateIdentity(Dimensions), weight, true);

    /// <summary>
    /// Creates a subspace spanned by the columns of a basis matrix.
    /// </summary>
    /// <param name="basisVectors">The basis vectors as columns, in user coordinates.</param>
    /// <param name="weight">The weight of the subspace.</param>
    /// <param name="assumeOrthonormal">True when the caller guarantees that the basis is already orthonormal.</param>
    /// <returns>The subspace.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override SylvesterSubspace Subspace(RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false) =>
        new SylvesterSubspace(this, basisVectors, weight, assumeOrthonormal);

    /// <summary>
    /// Creates a bivector from a coefficient matrix given in user coordinates.
    /// </summary>
    /// <param name="coefficientMatrix">The bivector coefficient matrix.</param>
    /// <returns>The bivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override SylvesterBivector BivectorFromCoefficientsMatrix(RealMatrix coefficientMatrix) =>
        new SylvesterBivector(this, coefficientMatrix);

    /// <summary>
    /// Recovers the bivector coefficient matrix from an isometry generator in user coordinates.
    /// </summary>
    /// <param name="bivector">The isometry generator L in user coordinates.</param>
    /// <returns>The coefficient matrix in user coordinates.</returns>
    public override RealMatrix BivectorCoefficientsFromIsometryGeneratorMatrix(RealMatrix bivector)
        => MapBivectorFromBaseSpace(BaseMetricSpace.BivectorCoefficientsFromIsometryGeneratorMatrix(MapOperatorToBaseSpace(bivector)));

    /// <summary>
    /// Recovers the isometry generator from a rotor matrix in user coordinates.
    /// </summary>
    /// <param name="rotor">The rotor matrix in user coordinates.</param>
    /// <returns>The isometry generator in user coordinates.</returns>
    public override RealMatrix BivectorIsometryGeneratorMatrixFromRotorMatrix(RealMatrix rotor)
    {
        // Conjugate the rotor into base coordinates, find the generator there, and map it back
        return MapOperatorFromBaseSpace(
            BaseMetricSpace.BivectorIsometryGeneratorMatrixFromRotorMatrix(MapOperatorToBaseSpace(rotor))
        );
    }

    /// <summary>
    /// Converts a bivector coefficient matrix C into the corresponding isometry generator L = C·M.
    /// </summary>
    /// <param name="bivector">The skew-symmetric bivector coefficient matrix C.</param>
    /// <returns>The metric-skew generator L = C·M.</returns>
    public override RealMatrix BivectorIsometryGeneratorFromCoefficientsMatrix(RealMatrix bivector)
    {
        return bivector * MetricMatrix;
    }

    /// <summary>
    /// Creates a similitude from its reflection normal vectors and scale factor, in user coordinates.
    /// </summary>
    /// <param name="normalVectors">The normal vectors as columns, in user coordinates.</param>
    /// <param name="scalingFactor">The scale factor s.</param>
    /// <returns>The similitude.</returns>
    public override SylvesterSimilitude Similitude(RealMatrix normalVectors, double scalingFactor = 1) =>
        new SylvesterSimilitude(this, normalVectors, scalingFactor);

    /// <summary>
    /// Builds the similitude of the exponential of a metric-skew generator L, by exponentiating T·L·T⁻¹ in the base space
    /// and factorising the result there.
    /// </summary>
    /// <param name="bivector">The metric-skew isometry generator L, which must be a square matrix of the space's size.</param>
    /// <returns>The similitude with scale 1.</returns>
    /// Throws ArgumentNullException when bivector is null.
    /// Throws ArgumentException when bivector is not square of the right size or is not metric-skew.
    public override SylvesterSimilitude SimilitudeFromBivectorIsometryGeneratorMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        // Check the size of the matrix
        var n = Dimensions;
        if (bivector.RowCount != n || bivector.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the metric space dimensions.", nameof(bivector));

        // Check that the matrix is metric-skew
        if (!IsMetricSkewSymmetric(bivector))
            throw new ArgumentException("Matrix is not a bivector isometry generator (metric skew-symmetric) of this space.", nameof(bivector));

        // Exponentiate in base coordinates, then factorise the result into reflections
        var canonRotor = BaseMetricSpace.ExpOfGeneratorCore(MapOperatorToBaseSpace(bivector));
        return FromBaseSimilitude(BaseMetricSpace.SimilitudeFromIsometryCore(canonRotor, 1.0));
    }

    /// <summary>
    /// Builds the similitude of the bivector with coefficient matrix C: forms the generator L = C·M, exponentiates
    /// T·L·T⁻¹ in the base space and factorises the result there.
    /// </summary>
    /// <param name="bivector">A skew-symmetric bivector coefficient matrix C of the space's size.</param>
    /// <returns>The similitude with scale 1.</returns>
    /// Throws ArgumentNullException when bivector is null.
    /// Throws ArgumentException when bivector is not of the right size or is not skew-symmetric within the zero tolerance.
    public override SylvesterSimilitude SimilitudeFromBivectorCoefficientsMatrix(RealMatrix bivector)
    {
        ArgumentNullException.ThrowIfNull(bivector);

        // Check the size of the matrix
        var n = Dimensions;
        if (bivector.RowCount != n || bivector.ColumnCount != n)
            throw new ArgumentException("Bivector matrix must match the space dimensions.", nameof(bivector));

        // Test skew-symmetry in the user's coordinates, then force it exactly
        var coefficients = DenseMatrix.OfMatrix(bivector);
        if (!QuadraticSpacesUtils.IsNearSkewSymmetric(coefficients.Values, n, Tolerances.Zero))
            throw new ArgumentException("Input matrix is not skew-symmetric", nameof(bivector));

        coefficients.EnforceSkewSymmetryInPlace();

        // Form the generator L = C·M, exponentiate it in base coordinates, and factorise the result
        var generator = BivectorIsometryGeneratorFromCoefficientsMatrix(coefficients);
        var canonRotor = BaseMetricSpace.ExpOfGeneratorCore(MapOperatorToBaseSpace(generator));
        return FromBaseSimilitude(BaseMetricSpace.SimilitudeFromIsometryCore(canonRotor, 1.0));
    }

    /// <summary>
    /// Builds the similitude of an isometry matrix with the given scale: validates the matrix in user coordinates, then
    /// factorises T·A·T⁻¹ in the base space.
    /// </summary>
    /// <param name="matrix">The isometry A in user coordinates.</param>
    /// <param name="scale">The finite scale factor of the similitude.</param>
    /// <returns>The similitude.</returns>
    /// Throws ArgumentNullException when matrix is null.
    /// Throws ArgumentException when matrix is not square of the right size, scale is not finite, or matrix is not a metric isometry.
    public override SylvesterSimilitude SimilitudeFromIsometryMatrix(RealMatrix matrix, double scale)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        // Check the size of the matrix
        var n = Dimensions;
        if (matrix.RowCount != n || matrix.ColumnCount != n)
            throw new ArgumentException("Matrix must be square and match the metric space dimensions.", nameof(matrix));

        // Check that the scale is finite
        if (!double.IsFinite(scale))
            throw new ArgumentException("Scaling factor must be finite.", nameof(scale));

        // Check that the matrix is an isometry of M
        if (!IsMetricIsometry(matrix))
            throw new ArgumentException("Matrix is not a metric isometry of this space.", nameof(matrix));

        // Factorise the conjugated matrix in base coordinates
        return FromBaseSimilitude(BaseMetricSpace.SimilitudeFromIsometryCore(MapOperatorToBaseSpace(matrix), scale));
    }

    /// <summary>
    /// Returns the invariant eigenspaces of a linear map given in user coordinates. The map is not conjugated into base
    /// coordinates; the eigenspaces are computed directly by the generalised eigenspace routine.
    /// </summary>
    /// <param name="linearMap">The linear map in user coordinates.</param>
    /// <returns>A dictionary from each eigenvalue to its eigenspace.</returns>
    public override Dictionary<Complex, SylvesterSubspace> GetInvariantEigenspaces(RealMatrix linearMap)
        => GetGeneralizedEigenspaces(linearMap);

    /// <summary>
    /// Makes the columns of a basis M-orthogonal by a spectral method. The Gram matrix of the basis is formed in base
    /// coordinates with the diagonal η, and its eigenvectors are used as the change of basis.
    /// </summary>
    /// <param name="basisVectors">The basis vectors as columns, in user coordinates.</param>
    /// <returns>The transformed basis, in user coordinates, whose columns are mutually M-orthogonal.</returns>
    public RealMatrix GetMetricOrthogonalBasis(RealMatrix basisVectors)
    {
        // Move the basis into base coordinates and weight it by the base metric
        var canonBasis = MapColumnVectorsToBaseSpace(basisVectors);
        var mCanonBasis = BaseMetricSpace.GetMetricWeightedColumnVectors(canonBasis);

        // Form the Gram matrix in base coordinates
        var gram = canonBasis.TransposeThisAndMultiply(mCanonBasis);

        // Diagonalise the Gram matrix; its eigenvectors give the M-orthogonal change of basis
        var evd = gram.Evd(Symmetricity.Symmetric);
        var w = evd.EigenVectors;

        var orthogonalBasis = basisVectors * w;
        return orthogonalBasis;
    }

    /// <summary>
    /// Makes the columns of a basis M-orthogonal by modified Gram–Schmidt, run in base coordinates with the diagonal η.
    /// Two passes are made for numerical orthogonality. A column whose metric norm is below the zero tolerance is
    /// skipped in the second pass; a null (isotropic) column in the first pass raises an error.
    /// </summary>
    /// <param name="basisVectors">The basis vectors as columns, in user coordinates.</param>
    /// <returns>The orthogonalised basis, in user coordinates.</returns>
    /// Throws InvalidOperationException when a column has a metric norm below the zero tolerance in the first pass.
    public RealMatrix GetMetricOrthogonalBasisViaMgs(RealMatrix basisVectors)
    {
        // Move the basis into base coordinates and read the diagonal of the base metric
        var uBasis = MapColumnVectorsToBaseSpace(basisVectors);
        var n = uBasis.RowCount;
        var k = uBasis.ColumnCount;
        var dValues = BaseMetricSpace.MetricMatrixDiagonal.AsArray() ?? BaseMetricSpace.MetricMatrixDiagonal.ToArray();

        // Dense fast path: work directly on the flat column values
        if (uBasis is DenseMatrix denseUBasis)
        {
            var uValues = denseUBasis.Values;

            // Two Gram–Schmidt passes, for numerical orthogonality
            for (var pass = 0; pass < 2; pass++)
            {
                for (var i = 0; i < k; i++)
                {
                    // Compute the η-norm of column i
                    var uOffset = i * n;
                    var uMu = 0.0;
                    for (var r = 0; r < n; r++)
                    {
                        var val = uValues[uOffset + r];
                        uMu += val * dValues[r] * val;
                    }

                    if (pass == 0 && Math.Abs(uMu) < Tolerances.Zero)
                        throw new InvalidOperationException("Encountered a null (isotropic) vector. Metric Gram-Schmidt cannot proceed in this indefinite metric.");

                    if (Math.Abs(uMu) < Tolerances.Zero) continue;

                    // Remove the component along column i from every later column
                    for (var j = i + 1; j < k; j++)
                    {
                        var vOffset = j * n;
                        var uMv = 0.0;
                        for (var r = 0; r < n; r++)
                            uMv += uValues[uOffset + r] * dValues[r] * uValues[vOffset + r];

                        var projCoeff = uMv / uMu;
                        for (var r = 0; r < n; r++)
                            uValues[vOffset + r] -= uValues[uOffset + r] * projCoeff;
                    }
                }
            }

            // Map the orthogonalised columns back to user coordinates
            return MapColumnVectorsFromBaseSpace(denseUBasis);
        }

        // General path: the same two passes, using the vector API of the base space
        for (var pass = 0; pass < 2; pass++)
        {
            for (var i = 0; i < k; i++)
            {
                // Compute the metric norm of column i in base coordinates
                var u = uBasis.Column(i);
                var uMu = BaseMetricSpace.InnerProduct(u, u);

                if (pass == 0 && Math.Abs(uMu) < Tolerances.Zero)
                    throw new InvalidOperationException("Encountered a null (isotropic) vector. Metric Gram-Schmidt cannot proceed in this indefinite metric.");

                if (Math.Abs(uMu) < Tolerances.Zero) continue;

                // Subtract the projection of u from every later column
                for (var j = i + 1; j < k; j++)
                {
                    var v = uBasis.Column(j);
                    var uMv = BaseMetricSpace.InnerProduct(u, v);
                    var projCoeff = uMv / uMu;
                    v.Subtract(u * projCoeff, v);
                    uBasis.SetColumn(j, v);
                }
                uBasis.SetColumn(i, u);
            }
        }

        // Map the orthogonalised columns back to user coordinates
        return MapColumnVectorsFromBaseSpace(uBasis);
    }

    /// <summary>
    /// Generates a random bivector isometry generator: a random one in base coordinates, mapped to user coordinates by T⁻¹·X·T.
    /// </summary>
    /// <param name="randomGenerator">The random number generator.</param>
    /// <param name="minValue">The lower bound of the random entries.</param>
    /// <param name="maxValue">The upper bound of the random entries.</param>
    /// <returns>A random isometry generator in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomBivectorIsometryGeneratorMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var canonGenerator = BaseMetricSpace.RandomBivectorIsometryGeneratorMatrix(randomGenerator, minValue, maxValue);
        return MapOperatorFromBaseSpace(canonGenerator);
    }

    /// <summary>
    /// Generates a random orthonormal matrix: a random one in base coordinates, mapped to user coordinates by T⁻¹·X·T.
    /// </summary>
    /// <returns>A random orthonormal matrix in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomOrthonormalMatrix()
    {
        var canonOrthonormal = BaseMetricSpace.RandomOrthonormalMatrix();
        return MapOperatorFromBaseSpace(canonOrthonormal);
    }

    /// <summary>
    /// Generates a random orthonormal matrix with the given random source and range, built in base coordinates and
    /// mapped to user coordinates by T⁻¹·X·T.
    /// </summary>
    /// <param name="randomGenerator">The random number generator.</param>
    /// <param name="minValue">The lower bound of the random entries.</param>
    /// <param name="maxValue">The upper bound of the random entries.</param>
    /// <returns>A random orthonormal matrix in user coordinates.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override RealMatrix RandomOrthonormalMatrix(Random randomGenerator, double minValue = -1, double maxValue = 1)
    {
        var canonOrthonormal = BaseMetricSpace.RandomOrthonormalMatrix(randomGenerator, minValue, maxValue);
        return MapOperatorFromBaseSpace(canonOrthonormal);
    }

    /// <summary>
    /// Returns a Sylvester space with the same base and scales whose frame is O·Q, so its metric is O·M·Oᵀ. With no
    /// matrix given, returns this space.
    /// </summary>
    /// <param name="orthogonalMatrix">The orthogonal matrix O, or null.</param>
    /// <returns>The re-framed space, or this space when orthogonalMatrix is null.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override SylvesterQuadraticSpace ToSylvesterSpace(RealMatrix? orthogonalMatrix = null)
    {
        if (orthogonalMatrix is null) return this;
        return Sylvester(BaseMetricSpace, SquaredScalingVector, orthogonalMatrix * OrthogonalFrame, Tolerances);
    }
}
