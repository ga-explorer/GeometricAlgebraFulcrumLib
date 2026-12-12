using System.Buffers;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Basis;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;
using GeometricAlgebraFulcrumLib.Utilities.Structures.IndexSets;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using MathNet.Numerics.LinearAlgebra.Factorization;
using RotationPlane = GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal.RotationPlane;
using Complex = System.Numerics.Complex;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// A subspace (blade) of a Grassmann space, whose metric is the identity. A blade of grade k is stored as an
/// orthonormal basis matrix Q ∈ ℝⁿˣᵏ (QᵀQ = I) whose columns span the subspace, together with a real weight w, so the
/// multivector is w·(q₁ ∧ q₂ ∧ ⋯ ∧ qₖ).
/// <para>
/// The identity metric and the orthonormal basis make the Gram matrix of the basis exactly the identity. Every
/// quantity that depends on it is therefore closed-form: |A|² = w², A⁻¹ = Ã/w², the projector is Q·Qᵀ, the
/// reciprocal basis is Q, the Hermitian conjugate is the reversion, and the undual is the Hodge dual. Comparisons
/// between two blades reduce to the k × k cross-Gram matrix QAᵀQB, whose singular values are the cosines of the
/// principal angles and whose determinant sign is the relative orientation.
/// </para>
/// The class is a read-only list of its basis vectors.
/// </summary>
public sealed class GrassmannSubspace : IReadOnlyList<RealVector>
{
    /// <summary>A new identity matrix of the given order, or the empty matrix for order 0.</summary>
    /// <param name="order">The order of the matrix.</param>
    private static DenseMatrix IdentityOfOrder(int order)
        => order == 0 ? new DenseMatrix(0, 0) : DenseMatrix.CreateIdentity(order);

    /// <summary>
    /// Checks that the arguments are non-null and that the basis row count equals the space dimension.
    /// </summary>
    private static void ValidateBasis(GrassmannSpace baseSpace, RealMatrix basisVectors)
    {
        ArgumentNullException.ThrowIfNull(baseSpace);
        ArgumentNullException.ThrowIfNull(basisVectors);

        if (basisVectors.RowCount != baseSpace.Dimensions)
            throw new ArgumentException($"Basis row count ({basisVectors.RowCount}) must match the space dimensions ({baseSpace.Dimensions}).", nameof(basisVectors));
    }

    /// <summary>
    /// Stores the basis and the weight. If assumeOrthonormal is false, the columns are orthonormalized and the resulting
    /// volume is folded into the weight. Non-finite entries or weights throw.
    /// </summary>
    /// <param name="basisVectors">The matrix whose columns are the spanning vectors.</param>
    /// <param name="weight">The scalar weight of the blade.</param>
    /// <param name="assumeOrthonormal">True if the columns are already orthonormal, so that no work is needed.</param>
    /// <param name="tolerances">The tolerances used for the rank and orthogonality tests.</param>
    private static (double Weight, RealMatrix BasisMatrix) InitializeBasis(RealMatrix basisVectors, double weight, bool assumeOrthonormal, NumericalLinearAlgebraTolerances tolerances)
    {
        ArgumentNullException.ThrowIfNull(basisVectors);

        if (!double.IsFinite(weight))
            throw new ArgumentException("Subspace weight must be finite.", nameof(weight));

        // Copy the input into a dense matrix and check that every entry is finite.
        var source = DenseMatrix.OfMatrix(basisVectors);
        var values = source.Values;
        for (var i = 0; i < values.Length; i++)
            if (!double.IsFinite(values[i]))
                throw new ArgumentException("Basis vectors must be finite.", nameof(basisVectors));

        var n = source.RowCount;
        var cols = source.ColumnCount;

        // Trusted orthonormal input, or an empty basis: store it unchanged.
        if (assumeOrthonormal || cols == 0)
            return (weight, source);

        // A single vector is normalized directly: q = v/‖v‖ and the weight is multiplied by ‖v‖.
        if (cols == 1)
        {
            var norm = QuadraticSpacesUtils.SafeNorm(values);

            if (norm <= tolerances.Zero)
                return (0d, new DenseMatrix(n, 0));
            
            for (var i = 0; i < n; i++) 
                values[i] /= norm;
                
            return (weight * norm, source);
        }

        // Several vectors: use QR when they are at most n in number, and an SVD otherwise.
        var (basis, scaledWeight) = cols <= n
            ? OrthonormalizeByQR(source, weight, tolerances)
            : OrthonormalizeBySvd(source, weight, tolerances);

        return (scaledWeight, basis);
    }

    /// <summary>
    /// Orthonormalizes k ≤ n columns by Householder QR, A = QR. The sign of each diagonal entry of R is made
    /// positive, and the weight is multiplied by the product of the diagonal entries. If R is rank deficient, the
    /// columns are re-derived from the SVD of R.
    /// </summary>
    /// <param name="a">The input basis, with n rows and k ≤ n columns.</param>
    /// <param name="weight">The weight to scale.</param>
    /// <param name="tolerances">The tolerances that define the rank threshold.</param>
    private static (RealMatrix Basis, double Weight) OrthonormalizeByQR(DenseMatrix a, double weight, NumericalLinearAlgebraTolerances tolerances)
    {
        var n = a.RowCount;
        var k = a.ColumnCount;

        var qr = a.QR(QRMethod.Thin);
        var q = DenseMatrix.OfMatrix(qr.Q);
        var r = DenseMatrix.OfMatrix(qr.R);
        var qv = q.Values;
        var rv = r.Values;

        // Make every diagonal entry of R non-negative by flipping the matching columns of Q and rows of R.
        var maxDiag = 0.0;
        for (var j = 0; j < k; j++)
        {
            if (rv[j * k + j] < 0.0)
            {
                for (var i = 0; i < n; i++) qv[j * n + i] = -qv[j * n + i];
                for (var c = j; c < k; c++) rv[c * k + j] = -rv[c * k + j];
            }

            maxDiag = Math.Max(maxDiag, rv[j * k + j]);
        }

        // A diagonal entry is significant when it exceeds Rank·max(maxDiag, 1), so that rank deficiency is detected.
        var threshold = Math.Max(maxDiag * tolerances.Rank, tolerances.Rank);

        var diagonal = new List<double>(k);
        var fullRank = true;
        for (var j = 0; j < k; j++)
        {
            var d = rv[j * k + j];
            if (!(d > threshold)) { fullRank = false; break; }
            diagonal.Add(d);
        }

        // Full rank: Q is the orthonormal basis, and the volume is the product of the diagonal of R.
        if (fullRank)
            return (q, weight * diagonal.GetProductViaLog());

        // Rank deficient: A = (Q·U_R)·Σ·V_Rᵀ, so the significant singular values give the volume.
        var svd = r.Svd(computeVectors: true);
        return FromSvd(q * svd.U, svd.S, svd.VT, weight, tolerances, n);
    }

    /// <summary>
    /// Orthonormalizes more vectors than the space dimension. The wedge of more than n vectors is zero, so the
    /// result has rank at most n and is computed from the SVD of the basis.
    /// </summary>
    /// <param name="a">The input basis with n rows and more than n columns.</param>
    /// <param name="weight">The weight to scale.</param>
    /// <param name="tolerances">The tolerances that define the rank threshold.</param>
    private static (RealMatrix Basis, double Weight) OrthonormalizeBySvd(DenseMatrix a, double weight, NumericalLinearAlgebraTolerances tolerances)
    {
        var svd = a.Svd(computeVectors: true);
        return FromSvd(svd.U, svd.S, svd.VT, weight, tolerances, a.RowCount);
    }

    /// <summary>
    /// Builds an orthonormal basis and a weight from an SVD A = U Σ Vᵀ. The rank is the number of singular values
    /// above max(σ₁·Rank, Rank). The basis is the first rank columns of U, and the weight is w·Π σᵢ times the sign
    /// of det V_r. If the rank is zero, the result is the zero blade.
    /// </summary>
    /// <param name="u">The left singular vectors.</param>
    /// <param name="s">The singular values, in descending order.</param>
    /// <param name="vt">The transposed right singular vectors.</param>
    /// <param name="weight">The weight to scale.</param>
    /// <param name="tolerances">The tolerances that define the rank threshold.</param>
    /// <param name="n">The row count of the ambient space.</param>
    private static (RealMatrix Basis, double Weight) FromSvd(RealMatrix u, RealVector s, RealMatrix vt, double weight, NumericalLinearAlgebraTolerances tolerances, int n)
    {
        var maxS = s.Count > 0 ? s[0] : 0.0;
        var threshold = Math.Max(maxS * tolerances.Rank, tolerances.Rank);

        var significant = new List<double>(s.Count);
        for (var i = 0; i < s.Count; i++)
            if (s[i] > threshold) significant.Add(s[i]);

        var rank = significant.Count;
        if (rank == 0)
            return (new DenseMatrix(n, 0), 0.0);

        var basis = DenseMatrix.OfMatrix(u.SubMatrix(0, n, 0, rank));
        var orientationSign = vt.SubMatrix(0, rank, 0, rank).DeterminantSign(tolerances.Zero);

        return (basis, weight * significant.GetProductViaLog() * orientationSign);
    }

    /// <summary>
    /// Computes w₁·w₂·det as a double. The direct product is used when it is finite and non-zero. Otherwise the product
    /// is computed through logarithms, which keeps the result finite whenever it is representable.
    /// </summary>
    /// <param name="w1">The first weight.</param>
    /// <param name="w2">The second weight.</param>
    /// <param name="det">The determinant data, holding its sign and the logarithm of its magnitude.</param>
    private static double WeightedDeterminant(double w1, double w2, DeterminantData det)
    {
        if (w1 == 0.0 || w2 == 0.0 || det.Sign.IsZero)
            return 0.0;

        var direct = w1 * w2 * det.Value;
        if (double.IsFinite(direct) && direct != 0.0)
            return direct;

        var totalSign = Math.Sign(w1) * Math.Sign(w2) * det.Sign;
        return totalSign * Math.Exp(Math.Log(Math.Abs(w1)) + Math.Log(Math.Abs(w2)) + det.LogOfAbs);
    }

    /// <summary>
    /// Inverts a square matrix through its SVD, zeroing singular values below the threshold
    /// max(Rank, n·Rank·σ₁). Used for stable inversion of small Gram-type matrices.
    /// </summary>
    /// <param name="matrix">The matrix to invert.</param>
    /// <param name="tolerances">The tolerances that define the threshold.</param>
    private static RealMatrix RobustInvert(RealMatrix matrix, NumericalLinearAlgebraTolerances tolerances)
    {
        var svd = matrix.Svd();
        var maxS = svd.S.Count > 0 ? svd.S[0] : 0.0;
        var threshold = Math.Max(tolerances.Rank, matrix.RowCount * tolerances.Rank * maxS);

        // Pseudo-inverse: V·Σ⁺·Uᵀ, with Σ⁺ holding 1/σ for significant singular values and 0 otherwise.
        var invS = new DenseMatrix(svd.S.Count, svd.S.Count);
        for (var i = 0; i < svd.S.Count; i++)
            invS[i, i] = svd.S[i] > threshold ? 1.0 / svd.S[i] : 0.0;

        return svd.VT.Transpose() * invS * svd.U.Transpose();
    }

    /// <summary>
    /// Multiplies each column of a matrix by the corresponding entry of a vector, M·diag(d), and returns a new matrix.
    /// </summary>
    /// <param name="m">The matrix M.</param>
    /// <param name="d">The column scale factors.</param>
    private static RealMatrix ScaleColumns(RealMatrix m, double[] d)
    {
        var result = DenseMatrix.OfMatrix(m);
        var values = result.Values;
        var rows = result.RowCount;

        for (var c = 0; c < d.Length; c++)
        {
            var factor = d[c];
            var offset = c * rows;
            for (var r = 0; r < rows; r++) values[offset + r] *= factor;
        }

        return result;
    }

    /// <summary>
    /// Creates a subspace from a matrix whose columns are the basis vectors.
    /// </summary>
    /// <param name="quadraticSpaceBase">The Grassmann space the subspace lives in.</param>
    /// <param name="basisVectors">The basis matrix B; its row count must equal the space dimension.</param>
    /// <param name="weight">The scalar weight w multiplying the blade.</param>
    /// <param name="assumeOrthonormal">When true, the caller guarantees the columns are orthonormal, so no orthogonalization is needed.</param>
    public static GrassmannSubspace FromColumnVectors(GrassmannSpace quadraticSpaceBase, RealMatrix basisVectors, double weight = 1.0, bool assumeOrthonormal = false)
    {
        return new GrassmannSubspace(quadraticSpaceBase, basisVectors, weight, assumeOrthonormal);
    }

    /// <summary>
    /// Creates a subspace spanned by a sequence of vectors, which become the columns of the basis matrix in order.
    /// </summary>
    /// <param name="quadraticSpaceBase">The Grassmann space the subspace lives in.</param>
    /// <param name="vectors">The spanning vectors; each must have length equal to the space dimension.</param>
    /// <param name="weight">The scalar weight w multiplying the blade.</param>
    /// <param name="assumeOrthonormal">When true, the vectors are assumed to be orthonormal already.</param>
    public static GrassmannSubspace FromVectors(GrassmannSpace quadraticSpaceBase, IEnumerable<RealVector> vectors, double weight = 1.0, bool assumeOrthonormal = false)
    {
        var matrix = DenseMatrix.Build.DenseOfColumnVectors(vectors);
        return new GrassmannSubspace(quadraticSpaceBase, matrix, weight, assumeOrthonormal);
    }

    /// <summary>
    /// Fits a best-fit k-dimensional linear subspace to a point cloud by principal component analysis.
    /// The points are stacked as the columns of a data matrix X ∈ ℝⁿˣᴺ, and the subspace is spanned by the
    /// leading left singular vectors of X. The effective rank r is the number of singular values σᵢ that
    /// exceed a threshold relative to σ₁, so the result does not depend on the units of the data.
    /// </summary>
    /// <param name="quadraticSpaceBase">The Grassmann space the points live in.</param>
    /// <param name="points">The data points, each of length equal to the space dimension.</param>
    /// <param name="subspaceDimension">The requested dimension d of the fitted subspace; must be non-negative.</param>
    /// <param name="weight">The scalar weight w multiplying the resulting blade.</param>
    /// <returns>A subspace of dimension min(r, d) whose basis is orthonormal.</returns>
    public static GrassmannSubspace FromPoints(GrassmannSpace quadraticSpaceBase, IEnumerable<RealVector> points, int subspaceDimension, double weight = 1.0)
    {
        ArgumentNullException.ThrowIfNull(quadraticSpaceBase);
        ArgumentNullException.ThrowIfNull(points);

        if (subspaceDimension < 0)
            throw new ArgumentOutOfRangeException(nameof(subspaceDimension));

        // Build the data matrix with one point per column and check that the points match the space.
        var dataMatrix = DenseMatrix.Build.DenseOfColumnVectors(points);
        if (dataMatrix.RowCount != quadraticSpaceBase.Dimensions)
            throw new ArgumentException("Point dimension must match the space dimensions.", nameof(points));

        // Singular value decomposition X = U Σ Vᵀ; the singular values are sorted in descending order.
        var svd = dataMatrix.Svd(computeVectors: true);
        var tolerances = quadraticSpaceBase.Tolerances;
        var maxS = svd.S.Count > 0 ? svd.S[0] : 0.0;
        var threshold = maxS * tolerances.Rank;

        // Count the numerically significant singular values to obtain the effective rank r.
        var effectiveRank = 0;
        for (var i = 0; i < svd.S.Count; i++)
            if (svd.S[i] > threshold) effectiveRank++;

        // Keep at most the requested number of principal directions, then take the matching columns of U.
        var k = Math.Min(effectiveRank, subspaceDimension);
        var basis = svd.U.SubMatrix(0, dataMatrix.RowCount, 0, k);

        return new GrassmannSubspace(quadraticSpaceBase, basis, weight, true);
    }

    /// <summary>
    /// Computes the invariant (generalized) eigenspaces of a linear map A on the Grassmann space. Each eigenvalue λ
    /// is mapped to the subspace where (A − λI)ᵏ vanishes, returned as a dictionary keyed by complex eigenvalue.
    /// </summary>
    /// <param name="quadraticSpaceBase">The Grassmann space on which the map acts.</param>
    /// <param name="linearMap">The matrix A representing the linear map.</param>
    public static Dictionary<Complex, GrassmannSubspace> GetInvariantEigenspaces(GrassmannSpace quadraticSpaceBase, RealMatrix linearMap)
    {
        return quadraticSpaceBase.GetGeneralizedEigenspaces(linearMap);
    }

    /// <summary>Unary plus: returns the subspace unchanged.</summary>
    public static GrassmannSubspace operator +(GrassmannSubspace subspaceBase) => subspaceBase;

    /// <summary>Unary minus: returns the subspace with its weight negated.</summary>
    public static GrassmannSubspace operator -(GrassmannSubspace subspaceBase) => subspaceBase.Negative();

    /// <summary>Adds a real scalar to a scalar-grade subspace (see AddScalarSubspace).</summary>
    public static GrassmannSubspace operator +(GrassmannSubspace subspace1, double subspace2) => subspace1.AddScalarSubspace(subspace2);

    /// <summary>Adds a real scalar to a scalar-grade subspace; the scalar is on the left.</summary>
    public static GrassmannSubspace operator +(double subspace1, GrassmannSubspace subspace2) => subspace2.AddScalarSubspace(subspace1);

    /// <summary>Adds a vector to a vector-grade subspace (see AddVectorSubspace).</summary>
    public static GrassmannSubspace operator +(GrassmannSubspace subspace1, RealVector subspace2) => subspace1.AddVectorSubspace(subspace2);

    /// <summary>Adds a vector to a vector-grade subspace; the vector is on the left.</summary>
    public static GrassmannSubspace operator +(RealVector subspace1, GrassmannSubspace subspace2) => subspace2.AddVectorSubspace(subspace1);

    /// <summary>Adds two subspaces of the same grade (see AddSubspace).</summary>
    public static GrassmannSubspace operator +(GrassmannSubspace subspace1, GrassmannSubspace subspace2) => subspace1.AddSubspace(subspace2);

    /// <summary>Subtracts a real scalar from a scalar-grade subspace.</summary>
    public static GrassmannSubspace operator -(GrassmannSubspace subspace1, double subspace2) => subspace1.SubtractScalarSubspace(subspace2);

    /// <summary>Computes scalar minus subspace, obtained as (−subspace) + scalar.</summary>
    public static GrassmannSubspace operator -(double subspace1, GrassmannSubspace subspace2) => subspace2.Negative().AddScalarSubspace(subspace1);

    /// <summary>Subtracts a vector from a vector-grade subspace.</summary>
    public static GrassmannSubspace operator -(GrassmannSubspace subspace1, RealVector subspace2) => subspace1.SubtractVectorSubspace(subspace2);

    /// <summary>Computes vector minus subspace, obtained as (−subspace) + vector.</summary>
    public static GrassmannSubspace operator -(RealVector subspace1, GrassmannSubspace subspace2) => subspace2.Negative().AddVectorSubspace(subspace1);

    /// <summary>Subtracts one subspace from another of the same grade.</summary>
    public static GrassmannSubspace operator -(GrassmannSubspace subspace1, GrassmannSubspace subspace2) => subspace1.SubtractSubspace(subspace2);

    /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the left.</summary>
    public static GrassmannSubspace operator *(double scalar, GrassmannSubspace subspaceBase) => subspaceBase.Times(scalar);

    /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the right.</summary>
    public static GrassmannSubspace operator *(GrassmannSubspace subspaceBase, double scalar) => subspaceBase.Times(scalar);

    /// <summary>Divides the weight of the subspace by a real scalar.</summary>
    public static GrassmannSubspace operator /(GrassmannSubspace subspaceBase, double scalar) => subspaceBase.Divide(scalar);

    
    /// <summary>The Grassmann space that this subspace belongs to.</summary>
    public GrassmannSpace BaseGrassmannSpace { get; }

    /// <summary>The orthonormal basis matrix Q ∈ ℝⁿˣᵏ. Its columns span the subspace, and it is always stored densely.</summary>
    internal RealMatrix BasisMatrix { get; private set; }

    /// <summary>The column-major values of the dense basis matrix. Read only.</summary>
    internal double[] BasisValues => ((DenseMatrix)BasisMatrix).Values;

    /// <summary>The scalar weight w of the blade. It is set only during construction and by the in-place weight updates.</summary>
    public double Weight { get; private set; }

    /// <summary>The absolute value |w| of the weight.</summary>
    public double AbsWeight => Math.Abs(Weight);

    /// <summary>The numerical tolerances, taken from the base space.</summary>
    public NumericalLinearAlgebraTolerances Tolerances => BaseGrassmannSpace.Tolerances;

    /// <summary>The dimension n of the ambient quadratic space, equal to the number of rows of the basis.</summary>
    public int SpaceDimensions => BasisMatrix.RowCount;

    /// <summary>The dimension k of the subspace, equal to the number of basis columns.</summary>
    public int SubspaceDimensions => BasisMatrix.ColumnCount;

    /// <summary>The dimension n − k of the dual subspace.</summary>
    public int DualSubspaceDimensions => SpaceDimensions - SubspaceDimensions;

    /// <summary>The grade of the blade, which equals its subspace dimension k.</summary>
    public int Grade => BasisMatrix.ColumnCount;

    /// <summary>The number of basis vectors, equal to the subspace dimension.</summary>
    public int Count => SubspaceDimensions;

    /// <summary>
    /// The Gram matrix G = QᵀQ of the orthonormal basis, which is the k × k identity (the empty matrix for k = 0).
    /// A new matrix is returned on each access.
    /// </summary>
    internal RealMatrix MetricGramMatrix => IdentityOfOrder(SubspaceDimensions);

    /// <summary>
    /// The Gram matrix of the spanning vectors scaled by the weight: c²·G = c²·I, with c = |w|^(1/k). (Negating the last
    /// spanning vector for a negative weight only flips off-diagonal entries, which are zero.) A scalar returns the
    /// empty matrix, and a unit weight returns I.
    /// </summary>
    public RealMatrix WeightedMetricGramMatrix
    {
        get
        {
            var k = SubspaceDimensions;
            var g = IdentityOfOrder(k);
            if (k == 0 || Weight.IsOne())
                return g;

            var c2 = Math.Pow(Math.Abs(Weight), 2.0 / k);
            g.Multiply(c2, g);
            return g;
        }
    }

    /// <summary>Returns the basis vector with the given index as a column of the basis matrix.</summary>
    /// <param name="index">The zero-based index of the basis vector.</param>
    public RealVector this[int index] => BasisMatrix.Column(index);

    /// <summary>Returns the entry at the given row and column of the basis matrix.</summary>
    /// <param name="row">The row index.</param>
    /// <param name="col">The column index.</param>
    public double this[int row, int col] => BasisMatrix[row, col];

    /// <summary>
    /// Creates a Grassmann subspace from a basis matrix and a weight. Only the space and the class's own factories
    /// create these objects, so the constructor is internal. The basis must have as many rows as the space dimension.
    /// </summary>
    /// <param name="space">The Grassmann space that contains the subspace.</param>
    /// <param name="basisVectors">The matrix whose columns are the basis vectors.</param>
    /// <param name="weight">The scalar weight w of the blade.</param>
    /// <param name="assumeOrthonormal">When true, the columns are taken as already orthonormal.</param>
    internal GrassmannSubspace(GrassmannSpace space, RealMatrix basisVectors, double weight, bool assumeOrthonormal)
    {
        ValidateBasis(space, basisVectors);

        BaseGrassmannSpace = space;
        (Weight, BasisMatrix) = InitializeBasis(
            basisVectors, 
            weight, 
            assumeOrthonormal, 
            space.Tolerances
        );
        
        Debug.Assert(IsValid(space.Tolerances.Equivalence));
    }

    /// <summary>
    /// The k × m cross-Gram matrix QAᵀ·QB between the bases of this subspace and another, evaluated with the shared
    /// fixed-order dot product. For two orthonormal bases its singular values are the cosines of the principal angles.
    /// </summary>
    /// <param name="other">The other subspace, in a space of the same dimension.</param>
    private DenseMatrix CrossGram(GrassmannSubspace other)
        => QuadraticSpacesUtils.CrossProduct(BasisValues, SubspaceDimensions, other.BasisValues, other.SubspaceDimensions, SpaceDimensions);

    /// <summary>
    /// Σᵢ sin²θᵢ over the principal angles between two subspaces of equal grade k, computed as the squared residual
    /// ‖QB − QA·(QAᵀQB)‖²_F. This is the same number as k − ‖QAᵀQB‖²_F, but it is formed without the cancellation
    /// of that difference, so it stays accurate when the spans nearly coincide.
    /// </summary>
    /// <param name="other">The other subspace, with the same grade and space dimension.</param>
    private double SumSquaredPrincipalSines(GrassmannSubspace other)
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;

        var c = CrossGram(other).Values;
        var a = BasisValues;
        var residual = (double[])other.BasisValues.Clone();

        // residual ← QB − QA·C, one column of QB at a time
        for (var j = 0; j < k; j++)
        {
            var target = residual.AsSpan(j * n, n);
            for (var i = 0; i < k; i++)
            {
                var cij = c[j * k + i];
                if (cij == 0.0) continue;

                var source = a.AsSpan(i * n, n);
                for (var r = 0; r < n; r++)
                    target[r] -= cij * source[r];
            }
        }

        return QuadraticSpacesUtils.Dot(residual, residual);
    }

    /// <summary>
    /// The relative orientation sign(det(QAᵀQB)) of two bases of equal grade k ≥ 1: +1 when the bases induce the same
    /// orientation on a common span, −1 when they induce opposite orientations, and 0 when the cross-Gram matrix is
    /// singular (the spans are not the same). For k = n this equals sign(det QA)·sign(det QB). Grades 1 and 2 use
    /// closed forms; higher grades use pivoted elimination with the zero tolerance as pivot threshold.
    /// </summary>
    /// <param name="other">The other subspace, with the same grade and space dimension.</param>
    private int RelativeOrientationSign(GrassmannSubspace other)
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;
        var a = BasisValues;
        var b = other.BasisValues;

        // Grade 1: the sign of the dot product of the two unit vectors.
        if (k == 1)
            return Math.Sign(QuadraticSpacesUtils.Dot(a.AsSpan(0, n), b.AsSpan(0, n)));

        // Grade 2: the sign of the 2×2 determinant of the cross-Gram matrix.
        if (k == 2)
        {
            var g00 = QuadraticSpacesUtils.Dot(a.AsSpan(0, n), b.AsSpan(0, n));
            var g01 = QuadraticSpacesUtils.Dot(a.AsSpan(0, n), b.AsSpan(n, n));
            var g10 = QuadraticSpacesUtils.Dot(a.AsSpan(n, n), b.AsSpan(0, n));
            var g11 = QuadraticSpacesUtils.Dot(a.AsSpan(n, n), b.AsSpan(n, n));
            return Math.Sign(Math.FusedMultiplyAdd(g00, g11, -g01 * g10));
        }

        // Higher grades: pivoted elimination on the k × k cross-Gram matrix, which is a fresh array.
        var cross = CrossGram(other).Values;
        return QuadraticSpacesUtils.DeterminantSignInPlace(cross, k, Tolerances.Zero, out _);
    }

    /// <summary>
    /// The shared case analysis of <see cref="AddSubspace"/> and <see cref="SubtractSubspace"/> for two nonzero blades
    /// of the same grade. For grades other than 0, 1, n − 1 and n the blades must be parallel: Σ sin²θᵢ over their
    /// principal angles must be within the equivalence tolerance times k.
    /// </summary>
    /// <param name="other">The second operand.</param>
    /// <param name="subtract">True for this − other, false for this + other.</param>
    private GrassmannSubspace CombineSameGrade(GrassmannSubspace other, bool subtract)
    {
        var k = SubspaceDimensions;
        var n = SpaceDimensions;

        if (other.SpaceDimensions != n)
            throw new ArgumentException("Subspaces must belong to spaces of the same dimension.", nameof(other));

        if (k != other.SubspaceDimensions)
        {
            throw new InvalidOperationException(subtract
                ? $"Dimension mismatch: Cannot subtract a grade-{other.SubspaceDimensions} subspace from a grade-{k} subspace."
                : $"Dimension mismatch: Cannot add a grade-{other.SubspaceDimensions} subspace to a grade-{k} subspace.");
        }

        var otherSign = subtract ? -1.0 : 1.0;

        if (k == 0) return WithWeight(Weight + otherSign * other.Weight);

        if (k == 1)
            return BaseGrassmannSpace.Vector(subtract ? ToVector() - other.ToVector() : ToVector() + other.ToVector());

        if (k == n - 1)
        {
            // Hyperplanes combine through their oriented Grassmann normals, which gives the normal of the result.
            var normal1 = GetGrassmannOrientedHyperplaneNormal();
            var normal2 = other.GetGrassmannOrientedHyperplaneNormal();
            return BaseGrassmannSpace.HyperplaneFromNormal(subtract ? normal1 - normal2 : normal1 + normal2);
        }

        // Pseudoscalars always share their span; any other grade must be parallel.
        if (k != n && !(SumSquaredPrincipalSines(other) <= Tolerances.Equivalence * k))
        {
            throw new InvalidOperationException(subtract
                ? "Subspaces are not parallel. Subtraction would result in a mathematically invalid or mixed-grade structure."
                : "Subspaces are not parallel. Addition would result in a mathematically invalid or mixed-grade structure.");
        }

        var relativeOrientation = (double)RelativeOrientationSign(other);
        return WithWeight(Weight + otherSign * other.Weight * relativeOrientation);
    }

    /// <summary>
    /// The blade obtained by applying a linear map to the basis (the outermorphism image). The result has weight
    /// <paramref name="weight"/> if the image keeps full rank; otherwise it is the zero blade. The constructor's rank
    /// handling would otherwise return a lower-grade span with non-zero weight.
    /// </summary>
    /// <param name="mappedBasis">The image of the basis under the linear map.</param>
    /// <param name="weight">The weight to assign to the image.</param>
    private GrassmannSubspace FromLinearImage(RealMatrix mappedBasis, double weight)
    {
        var k = mappedBasis.ColumnCount;
        var result = BaseGrassmannSpace.Subspace(mappedBasis, weight, assumeOrthonormal: false);
        return result.SubspaceDimensions == k ? result : BaseGrassmannSpace.ScalarZero();
    }

    /// <summary>
    /// Contraction of the blade by a vector, v⌋A = w·‖c‖·(oriented complement of c within A), where c = Qᵀv are the
    /// coordinates of the projection of v. A Householder reflection that maps c onto a multiple of e₁ supplies the last
    /// k − 1 reflected columns as the new basis. The zero test is relative to ‖v‖. The right contraction differs only
    /// by the sign (−1)^(k−1).
    /// </summary>
    /// <param name="v">The vector to contract with.</param>
    /// <param name="right">True for the right contraction A⌊v, false for the left contraction v⌋A.</param>
    private GrassmannSubspace VectorContraction(RealVector v, bool right)
    {
        ArgumentNullException.ThrowIfNull(v);

        var k = SubspaceDimensions;
        if (k == 0) return BaseGrassmannSpace.ScalarZero();

        var c = ((DenseVector)GetMetricCrossVector(v)).Values;
        if (k == 1) return BaseGrassmannSpace.Scalar(Weight * c[0]);

        var cNorm = QuadraticSpacesUtils.SafeNorm(c);
        var vNorm = QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(v));
        if (!(cNorm > Tolerances.Zero * vNorm))
            return BaseGrassmannSpace.ScalarZero();

        // Build the Householder vector from the unit vector c/‖c‖, with the sign chosen to avoid cancellation.
        var vH = new double[k];
        for (var i = 0; i < k; i++) vH[i] = c[i] / cNorm;

        var sign = vH[0] >= 0.0 ? 1.0 : -1.0;
        vH[0] += sign;
        var reflectionFactor = 2.0 / QuadraticSpacesUtils.Dot(vH, vH);

        // The columns 2…k of the Householder matrix, with the first one sign-corrected, span the orthogonal complement of c.
        var nullspace = new DenseMatrix(k, k - 1);
        var ns = nullspace.Values;
        for (var j = 0; j < k - 1; j++)
        {
            var col = j + 1;
            var colSign = j == 0 ? -1.0 : 1.0;

            for (var i = 0; i < k; i++)
            {
                var delta = i == col ? 1.0 : 0.0;
                ns[j * k + i] = (delta - reflectionFactor * vH[i] * vH[col]) * colSign;
            }
        }

        // The weight picks up ‖c‖ and a sign; the right contraction flips the sign when k − 1 is odd.
        var weight = Weight * (-sign * cNorm);
        if (right && (k - 1) % 2 != 0) weight = -weight;

        return BaseGrassmannSpace.Subspace(BasisMatrix * nullspace, weight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Factors the vector Q·x out of the blade, giving A = B ∧ (Q·x). A Householder reflection H is built with
    /// H·u = −sign·e_k, where u = x/‖x‖. The columns Q·H·e_j for j &lt; k − 1 (with the first one sign-corrected) form
    /// a basis of B that satisfies det[B, u] = +1, so B has weight w/‖x‖. A grade-1 subspace gives a scalar.
    /// </summary>
    /// <param name="x">The coordinates of the vector in the subspace basis.</param>
    private GrassmannSubspace FactorOutLocalVector(RealVector x)
    {
        var k = SubspaceDimensions;
        var n = SpaceDimensions;
        var xValues = QuadraticSpacesUtils.ValuesOf(x);

        var xNorm = QuadraticSpacesUtils.SafeNorm(xValues);
        if (!(xNorm > 0.0) || !double.IsFinite(xNorm))
            throw new InvalidOperationException("The vector to factor out has a zero (or non-finite) component in this subspace.");

        if (k == 1) return BaseGrassmannSpace.Scalar(Weight / xValues[0]);

        // Householder vector built from u = x/‖x‖, with the sign chosen to avoid cancellation.
        var vH = new double[k];
        for (var i = 0; i < k; i++) vH[i] = xValues[i] / xNorm;

        var sign = vH[k - 1] >= 0.0 ? 1.0 : -1.0;
        vH[k - 1] += sign;
        var reflectionFactor = 2.0 / QuadraticSpacesUtils.Dot(vH, vH);      // ‖vH‖² = 2 + 2|u_k| ≥ 2

        // w = Q·vH is the image of the Householder vector in the ambient space.
        var q = BasisValues;
        var w = new double[n];
        for (var j = 0; j < k; j++)
        {
            var c = vH[j];
            if (c == 0.0) continue;

            var offset = j * n;
            for (var i = 0; i < n; i++) w[i] += c * q[offset + i];
        }

        // Apply the reflection to the first k − 1 basis columns to obtain the complementary basis B.
        var basis = new DenseMatrix(n, k - 1);
        var b = basis.Values;
        for (var j = 0; j < k - 1; j++)
        {
            var colSign = j == 0 && sign < 0.0 ? -1.0 : 1.0;
            var h = vH[j] * reflectionFactor;
            var offset = j * n;

            for (var i = 0; i < n; i++)
                b[offset + i] = (q[offset + i] - h * w[i]) * colSign;
        }

        return BaseGrassmannSpace.Subspace(basis, Weight / xNorm, assumeOrthonormal: true);
    }

    /// <summary>True if the weight is finite and the basis is orthonormal to the default tolerance.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid() => IsValid(Tolerances.Equivalence);

    /// <summary>
    /// Checks the structure of the subspace: the weight must be finite, and the basis must satisfy QᵀQ = I to the
    /// given tolerance. A scalar is always valid.
    /// </summary>
    /// <param name="tolerance">The tolerance for the orthonormality test.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsValid(double tolerance)
    {
        if (Weight.IsNaNOrInfinite()) return false;
        if (SubspaceDimensions == 0) return true;
        return BasisMatrix.TransposeThisAndMultiply(BasisMatrix).IsNearIdentity(tolerance);
    }

    /// <summary>True if the weight is exactly zero.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsZero() => Weight.IsZero();

    /// <summary>True if the absolute value of the weight is within the equivalence tolerance of one.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearUnitWeight() => Weight.Abs().IsNearOne(Tolerances.Equivalence);

    /// <summary>True if the weight is near zero, using the zero tolerance.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearZero() => Weight.IsNearZero(Tolerances.Zero);

    /// <summary>True if the weight is near zero, using the given tolerance.</summary>
    /// <param name="tolerance">The tolerance to compare against.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsNearZero(double tolerance) => Weight.IsNearZero(tolerance);

    /// <summary>True if the grade is 0 (a scalar).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsScalar() => Grade == 0;

    /// <summary>True if the grade is 1 (a vector).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsVector() => Grade == 1;

    /// <summary>True if the grade is 2 (a bivector).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsBivector() => Grade == 2;

    /// <summary>True if the grade is 3 (a trivector).</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsTrivector() => Grade == 3;

    /// <summary>True if the grade equals the given value.</summary>
    /// <param name="grade">The grade to test.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOfGrade(int grade) => Grade == grade;

    /// <summary>
    /// Tests whether two subspaces are the same as unoriented sets of vectors, ignoring weight and orientation. The
    /// spans coincide when Σᵢ sin²θᵢ over the principal angles is zero, up to the geometric tolerance times k.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public bool IsSameSpan(GrassmannSubspace other)
    {
        if (ReferenceEquals(this, other)) return true;

        var k = SubspaceDimensions;
        var n = SpaceDimensions;

        if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;
        if (k == 0 || k == n) return true;

        return SumSquaredPrincipalSines(other) <= Tolerances.Geometric * k;
    }

    /// <summary>
    /// Tests whether two subspaces have the same span and the same orientation (the same blade up to positive scale).
    /// Scalars compare by the sign of their weights. Otherwise the weight signs are multiplied by the relative
    /// orientation sign(det(QAᵀQB)), which also covers pseudoscalars.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public bool IsSameOrientedSpan(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (ReferenceEquals(this, other)) return true;

        var k = SubspaceDimensions;
        var n = SpaceDimensions;

        if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;
        if (k == 0) return Math.Sign(Weight) == Math.Sign(other.Weight);

        var signA = Math.Sign(Weight);
        var signB = Math.Sign(other.Weight);
        if (signA == 0 || signB == 0) return false;

        // Pseudoscalars always share their span; other grades must be tested.
        if (k != n && !IsSameSpan(other)) return false;

        return signA * signB * RelativeOrientationSign(other) > 0;
    }

    /// <summary>
    /// Tests equality of the two blades: same span, same orientation, and the same magnitude to within the geometric
    /// tolerance. Two zero-weight subspaces of the same shape are considered equal.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public bool IsSameSubspace(GrassmannSubspace other)
    {
        if (ReferenceEquals(this, other)) return true;

        var k = SubspaceDimensions;
        var n = SpaceDimensions;
        if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;

        var w1 = AbsWeight;
        var w2 = other.AbsWeight;

        if (w1 <= Tolerances.Zero && w2 <= Tolerances.Zero) return true;
        if (w1 <= Tolerances.Zero || w2 <= Tolerances.Zero) return false;
        if (!IsSameOrientedSpan(other)) return false;

        return w1.IsNearEqual(w2, Tolerances.Geometric * Math.Max(1, Math.Max(w1, w2)));
    }

    /// <summary>
    /// Tests whether this subspace is the negative of the other: the same span, but the opposite orientation
    /// with equal magnitude. The relative scale must be close to −1.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public bool IsNegativeSubspace(GrassmannSubspace other)
    {
        if (ReferenceEquals(this, other)) return false;

        var k = SubspaceDimensions;
        var n = SpaceDimensions;
        if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;
        if (Math.Abs(Weight) <= Tolerances.Zero || Math.Abs(other.Weight) <= Tolerances.Zero) return false;
        if (!IsSameSpan(other)) return false;

        return GetRelativeScale(other).IsNearMinusOne(Tolerances.Geometric);
    }

    /// <summary>
    /// Tests whether two subspaces are the same up to orientation: the same span, with the same magnitude and the
    /// relative scale ±1, regardless of orientation.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public bool IsSameUnorientedSubspace(GrassmannSubspace other)
    {
        if (ReferenceEquals(this, other)) return true;

        var k = SubspaceDimensions;
        var n = SpaceDimensions;
        if (k != other.SubspaceDimensions || n != other.SpaceDimensions) return false;
        if (Math.Abs(Weight) <= Tolerances.Zero && Math.Abs(other.Weight) <= Tolerances.Zero) return true;
        if (Math.Abs(Weight) <= Tolerances.Zero || Math.Abs(other.Weight) <= Tolerances.Zero) return false;
        if (!IsSameSpan(other)) return false;

        return GetRelativeScale(other).Abs().IsNearOne(Tolerances.Geometric);
    }

    /// <summary>
    /// The scalar λ such that this blade equals λ times the other blade, where both have the same span:
    /// λ = (wA / wB)·sign(det(QAᵀQB)). The orientation factor is 0 when the cross-Gram matrix is singular. Throws if
    /// the shapes differ or the other weight is zero.
    /// </summary>
    /// <param name="other">The subspace to compare against.</param>
    public double GetRelativeScale(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var k = SubspaceDimensions;
        var n = SpaceDimensions;

        if (k != other.SubspaceDimensions || n != other.SpaceDimensions)
            throw new ArgumentException("Subspaces must share the same ambient and subspace dimensions.", nameof(other));

        if (Math.Abs(other.Weight) < Tolerances.Zero)
            throw new ArgumentException("Cannot compute relative scale against a zero-weight subspace.", nameof(other));

        if (k == 0) return Weight / other.Weight;

        return (Weight / other.Weight) * RelativeOrientationSign(other);
    }

    /// <summary>
    /// Tests orthogonality: true when the cross-Gram matrix QAᵀQB has Frobenius norm below the geometric tolerance.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOrthogonalTo(GrassmannSubspace other)
        => GetCrossGramMatrix(other).FrobeniusNorm() < Tolerances.Geometric;

    /// <summary>
    /// Tests whether two subspaces of equal dimension are isoclinic: all their principal angles are equal, so that
    /// the largest and smallest singular values of the cross-Gram matrix agree to within the geometric tolerance.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public bool IsIsoclinicTo(GrassmannSubspace other)
    {
        if (SubspaceDimensions != other.SubspaceDimensions) return false;
        if (ReferenceEquals(this, other)) return true;

        var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
        var svd = crossGram.Svd(computeVectors: false);

        if (svd.S.Count == 0) return true;
        var maxCos = svd.S[0];
        var minCos = svd.S[^1];

        return maxCos - minCos < Tolerances.Geometric;
    }

    /// <summary>
    /// Tests whether the other subspace lies inside this one. Each column of the other basis is projected onto this
    /// subspace, and containment holds when the residual Frobenius norm of B₂ − B₁B₁ᵀB₂ is below the geometric tolerance.
    /// </summary>
    /// <param name="other">The subspace to test.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(GrassmannSubspace other)
    {
        var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
        var residualNorm = (other.BasisMatrix - BasisMatrix * crossGram).FrobeniusNorm();
        return residualNorm < Tolerances.Geometric;
    }

    /// <summary>
    /// Tests whether a vector lies in the subspace: the residual v − Q·Qᵀ·M·v must be small relative to ‖v‖.
    /// The zero vector is always contained, and no vector is contained in a scalar.
    /// </summary>
    /// <param name="vector">The vector to test.</param>
    public bool ContainsVector(RealVector vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        if (vector.Count != SpaceDimensions)
            throw new ArgumentException("Vector dimension must match ambient space dimension.", nameof(vector));

        var norm = QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(vector));
        if (norm == 0.0) return true;
        if (SubspaceDimensions == 0) return false;

        var residual = vector - BasisMatrix * BasisMatrix.TransposeThisAndMultiply(vector);
        return residual.L2Norm() <= Tolerances.Geometric * norm;
    }

    /// <summary>The Hermitian norm squared |A|²_H = w². (det G = 1 for the orthonormal basis.)</summary>
    public double HermitianNormSquared() => Weight * Weight;

    /// <summary>The Hermitian norm |A|_H = |w|.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double HermitianNorm() => Math.Abs(Weight);

    /// <summary>The magnitude squared A·Ã = w². (det G = 1 for the orthonormal basis.)</summary>
    public double MagnitudeSquared() => Weight * Weight;

    /// <summary>The signed squared magnitude A*A = (−1)^(k(k−1)/2)·w². The sign follows the reversion rule for the grade.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Squared()
    {
        var mag2 = MagnitudeSquared();
        return SubspaceDimensions.ReverseIsNegativeOfGrade() ? -mag2 : mag2;
    }

    /// <summary>The magnitude |A| = |w|.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Magnitude() => Math.Abs(Weight);

    /// <summary>The metric volume √|det G| of the basis, which is 1 for an orthonormal basis of the identity metric.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double MetricVolume() => 1.0;

    /// <summary>
    /// The factor that multiplies the unit pseudoscalar e₁∧⋯∧eₙ to give this blade when it is a full-grade subspace:
    /// w·sign(det Q). Returns 0 if the orientation is zero. Throws if the subspace does not span the whole space.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double PseudoscalarScalingFactor()
    {
        var orientation = PseudoscalarOrientation();
        if (orientation.IsZero) return 0d;

        return orientation.IsPositive ? Weight : -Weight;
    }

    /// <summary>
    /// The orientation of a full-grade subspace (k = n): the sign of det Q, or zero when the weight is zero. The
    /// determinant sign uses pivoted elimination on a pooled copy of the basis. Throws if the subspace does not span
    /// the whole space.
    /// </summary>
    public IntegerSign PseudoscalarOrientation()
    {
        var n = SpaceDimensions;
        if (SubspaceDimensions != n)
            throw new InvalidOperationException("Subspace must span the full quadratic space (k = n) to evaluate relative orientation.");
        if (n == 0 || Math.Abs(Weight) <= Tolerances.Zero) return IntegerSign.Zero;

        var length = n * n;
        var buffer = ArrayPool<double>.Shared.Rent(length);

        try
        {
            Array.Copy(BasisValues, 0, buffer, 0, length);

            var sign = QuadraticSpacesUtils.DeterminantSignInPlace(buffer.AsSpan(0, length), n, Tolerances.Zero, out _);
            return sign > 0 ? IntegerSign.Positive : sign < 0 ? IntegerSign.Negative : IntegerSign.Zero;
        }
        finally
        {
            ArrayPool<double>.Shared.Return(buffer);
        }
    }

    /// <summary>
    /// Volume-change factor √(|det G_new| / |det G_old|) when the blade is mapped onto newSubspace. Both bases are
    /// orthonormal, so both Gram determinants are 1 and the factor is 1. Returns zero if either operand has zero weight.
    /// </summary>
    /// <param name="newSubspace">The subspace after the transformation.</param>
    public double GetVolumeContractionFactor(GrassmannSubspace newSubspace)
    {
        ArgumentNullException.ThrowIfNull(newSubspace);

        return IsZero() || newSubspace.IsZero() ? 0.0 : 1.0;
    }

    /// <summary>
    /// Effective volume-change factor |w_new / w_old| · √(|det G_new| / |det G_old|) = |w_new / w_old|, which is the
    /// ratio of the blade magnitudes. Returns zero if either operand has zero weight.
    /// </summary>
    /// <param name="newSubspace">The subspace after the transformation.</param>
    public double GetEffectiveVolumeContractionFactor(GrassmannSubspace newSubspace)
    {
        var volume = GetVolumeContractionFactor(newSubspace);
        return volume == 0.0 ? 0.0 : Math.Abs(newSubspace.Weight / Weight);
    }

    /// <summary>Returns a copy of the same blade with the weight replaced by the given value. The basis is unchanged.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace WithWeight(double weight)
    {
        if (!weight.IsValid()) throw new ArgumentException(nameof(weight));

        return BaseGrassmannSpace.Subspace(BasisMatrix, weight, true);
    }

    /// <summary>Returns a copy with the weight multiplied by the given factor.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace WithScaledWeight(double scalingFactor) => WithWeight(Weight * scalingFactor);

    /// <summary>Returns an independent copy of the subspace.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Clone() => BaseGrassmannSpace.Subspace(BasisMatrix, Weight, true);

    /// <summary>Returns the subspace with negated weight, that is −A.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Negative() => WithWeight(-Weight);

    /// <summary>Returns the subspace scaled by a real number, that is s·A.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Times(double scalar) => WithWeight(Weight * scalar);

    /// <summary>Returns the subspace divided by a real number, that is A / s.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Divide(double scalar) => WithWeight(Weight / scalar);

    /// <summary>Returns A / |A|, where |A| is the magnitude of the blade.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace DivideByMagnitude() => Divide(Magnitude());

    /// <summary>Returns A / |A|², where |A|² is the squared magnitude of the blade.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace DivideByMagnitudeSquared() => Divide(MagnitudeSquared());

    /// <summary>Sets the weight of this object directly and returns it. Used internally by in-place updates.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal GrassmannSubspace SetWeightInPlace(double weight)
    {
        if (!weight.IsValid()) throw new ArgumentException(nameof(weight));
        if (Weight != weight) Weight = weight;
        return this;
    }

    /// <summary>Negates the weight of this object in place.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal GrassmannSubspace NegateWeightInPlace() => SetWeightInPlace(-Weight);

    /// <summary>Multiplies the weight of this object by a factor in place.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal GrassmannSubspace ScaleWeightInPlace(double scalingFactor) => SetWeightInPlace(Weight * scalingFactor);

    /// <summary>
    /// Adds a real scalar to this subspace. Allowed only when the subspace is a scalar (grade 0) or zero; mixed-grade
    /// sums are not supported. Adding zero returns this subspace unchanged.
    /// </summary>
    /// <param name="scalar">The real number to add.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace AddScalarSubspace(double scalar)
    {
        if (!scalar.IsValid()) throw new InvalidOperationException("NAN not allowed");
        if (IsZero()) return BaseGrassmannSpace.Scalar(scalar);
        if (scalar.IsZero()) return this;
        return SubspaceDimensions == 0
            ? BaseGrassmannSpace.Scalar(Weight + scalar)
            : throw new InvalidOperationException("Cannot add a scalar to a non-scalar subspace. Mixed-grade multivectors are not supported.");
    }

    /// <summary>
    /// Adds a vector to this subspace. Allowed only when the subspace is a vector (grade 1) or zero. The sum is
    /// formed in ℝⁿ as w·q + v.
    /// </summary>
    /// <param name="vector">The vector to add.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace AddVectorSubspace(RealVector vector)
    {
        if (IsZero()) return BaseGrassmannSpace.Vector(vector);
        if (vector.IsZero()) return this;
        return SubspaceDimensions == 1
            ? BaseGrassmannSpace.Vector(ToVector() + vector)
            : throw new InvalidOperationException("Cannot add a vector to a non-vector subspace. Dimension mismatch.");
    }

    /// <summary>
    /// Adds two subspaces of the same grade k. Scalars add their weights; vectors add as vectors; hyperplanes add their
    /// oriented normals; pseudoscalars add with the relative orientation sign; and other grades are allowed only when
    /// the two blades are parallel (equal spans), in which case the weights add with the relative orientation sign.
    /// Otherwise the method throws.
    /// </summary>
    /// <param name="other">The subspace to add.</param>
    public GrassmannSubspace AddSubspace(GrassmannSubspace other)
    {
        if (IsZero()) return other;
        if (other.IsZero()) return this;

        return CombineSameGrade(other, subtract: false);
    }

    /// <summary>
    /// Subtracts a real scalar from this subspace. Same rules as AddScalarSubspace.
    /// </summary>
    /// <param name="scalar">The real number to subtract.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace SubtractScalarSubspace(double scalar)
    {
        if (!scalar.IsValid()) throw new InvalidOperationException("NAN not allowed");
        if (IsZero()) return BaseGrassmannSpace.Scalar(-scalar);
        if (scalar.IsZero()) return this;
        return SubspaceDimensions == 0
            ? BaseGrassmannSpace.Scalar(Weight - scalar)
            : throw new InvalidOperationException("Cannot subtract a scalar from a non-scalar subspace. Mixed-grade multivectors are not supported.");
    }

    /// <summary>
    /// Subtracts a vector from this subspace, formed in ℝⁿ as w·q − v. Same rules as AddVectorSubspace.
    /// </summary>
    /// <param name="vector">The vector to subtract.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace SubtractVectorSubspace(RealVector vector)
    {
        if (IsZero()) return BaseGrassmannSpace.Vector(-vector);
        if (vector.IsZero()) return this;
        return SubspaceDimensions == 1
            ? BaseGrassmannSpace.Vector(ToVector() - vector)
            : throw new InvalidOperationException("Cannot subtract a vector from a non-vector subspace. Dimension mismatch.");
    }

    /// <summary>
    /// Subtracts another subspace of the same grade. Follows the same case analysis as AddSubspace, with hyperplane
    /// normals subtracted and the weights combined as w₁ − w₂·(relative orientation).
    /// </summary>
    /// <param name="other">The subspace to subtract.</param>
    public GrassmannSubspace SubtractSubspace(GrassmannSubspace other)
    {
        if (IsZero()) return other.Negative();
        if (other.IsZero()) return this;

        return CombineSameGrade(other, subtract: true);
    }

    /// <summary>Returns a copy of the basis matrix.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix GetBasisMatrix() => BasisMatrix.Clone();

    /// <summary>Returns the basis matrix multiplied by the weight, that is w·Q.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealMatrix GetWeightedBasisMatrix() => Weight * BasisMatrix;

    /// <summary>Returns the basis vector with the given index.</summary>
    /// <param name="index">The zero-based index of the basis vector.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector BasisVector(int index) => BasisMatrix.Column(index);

    /// <summary>Enumerates the basis vectors, one column at a time.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<RealVector> BasisVectors() => BasisMatrix.EnumerateColumns();

    /// <summary>
    /// Enumerates k vectors whose wedge product is the blade, each scaled by |w|^(1/k), with the sign of the weight
    /// carried by the last vector. A zero-scaled weight produces an empty sequence.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<RealVector> SpanningVectors()
    {
        var weight = Math.Pow(AbsWeight, 1d / Grade);
        if (weight.IsNearZero(Tolerances.Zero)) yield break;

        for (var i = 0; i < Grade; i++)
        {
            var w = i == Grade - 1 && Weight < 0 ? -weight : weight;
            yield return BasisMatrix.Column(i) * w;
        }
    }

    /// <summary>Returns the components of the basis vectors as vectors. Equal to <see cref="BasisVectors"/>.</summary>
    public IEnumerable<RealVector> GetBasisVectors() => BasisMatrix.Columns();

    /// <summary>Returns each basis vector as its own grade-1 subspace in the same space.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<GrassmannSubspace> BasisVectorsAsSubspaces() => BasisVectors().Select(v => BaseGrassmannSpace.Vector(v));

    /// <summary>Returns each spanning vector (see SpanningVectors) as its own grade-1 subspace in the same space.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<GrassmannSubspace> SpanningVectorsAsSubspaces() => SpanningVectors().Select(v => BaseGrassmannSpace.Vector(v));

    /// <summary>Returns an enumerator over the basis vectors, in column order.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerator<RealVector> GetEnumerator() => BasisMatrix.EnumerateColumns().GetEnumerator();

    /// <summary>Non-generic form of GetEnumerator, required by IEnumerable.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Returns the vector of a grade-1 subspace as a real vector, w·q₁. Throws if the subspace is not a vector.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector ToVector() => IsVector() ? BasisMatrix.Column(0) * Weight : throw new InvalidOperationException();

    /// <summary>Converts a grade-1 subspace in two dimensions into a 2D vector, scaled by the weight.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D ToVector2D()
    {
        if (!IsVector() || SpaceDimensions != 2) throw new InvalidOperationException();
        return LinFloat64Vector2D.Create(Weight * BasisMatrix[0, 0], Weight * BasisMatrix[1, 0]);
    }

    /// <summary>Converts a grade-1 subspace in three dimensions into a 3D vector, scaled by the weight.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D ToVector3D()
    {
        if (!IsVector() || SpaceDimensions != 3) throw new InvalidOperationException();
        return LinFloat64Vector3D.Create(Weight * BasisMatrix[0, 0], Weight * BasisMatrix[1, 0], Weight * BasisMatrix[2, 0]);
    }

    /// <summary>Converts a grade-1 subspace in four dimensions into a 4D vector, scaled by the weight.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector4D ToVector4D()
    {
        if (!IsVector() || SpaceDimensions != 4) throw new InvalidOperationException();
        return LinFloat64Vector4D.Create(Weight * BasisMatrix[0, 0], Weight * BasisMatrix[1, 0], Weight * BasisMatrix[2, 0], Weight * BasisMatrix[3, 0]);
    }

    /// <summary>Converts a grade-1 subspace into an n-dimensional vector object.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector ToVectorNd() => ToVector().ToVectorNd();

    /// <summary>
    /// Returns the components w·q₁ of a grade-1 subspace as a new array. Throws if the subspace is not a vector.
    /// </summary>
    public double[] ToVectorAsArray1D()
    {
        if (!IsVector()) throw new InvalidOperationException("Subspace must be of grade 1 to be converted to a vector.");

        var n = SpaceDimensions;
        var result = new double[n];
        ToVectorCopyToArray1D(result, 0, n);
        return result;
    }

    /// <summary>
    /// Copies the leading weighted components w·q₁ of a grade-1 subspace into an existing array, starting at the given
    /// offset. Throws if the length exceeds the space dimension or the destination is too small.
    /// </summary>
    /// <param name="destination">The array that receives the components.</param>
    /// <param name="offset">The index at which to start writing.</param>
    /// <param name="length">The number of components to copy.</param>
    public void ToVectorCopyToArray1D(double[] destination, int offset, int length)
    {
        if (!IsVector()) throw new InvalidOperationException("Subspace must be of grade 1 to be converted to a vector.");
        if (length > SpaceDimensions) throw new ArgumentOutOfRangeException(nameof(length), "Length cannot exceed ambient dimensions.");
        if (offset + length > destination.Length) throw new ArgumentException("Destination array is too small for the requested offset and length.");

        var weight = Weight;
        var values = BasisValues;
        for (var i = 0; i < length; i++)
            destination[offset + i] = weight * values[i];
    }

    /// <summary>Returns the vector form of a grade-1 subspace as a Geometric Algebra scalar-indexed vector.</summary>
    /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Scalar ToVGaScalar(double scalingFactor = 1d)
    {
        if (!IsScalar()) throw new InvalidOperationException();
        return XGaFloat64Processor.Euclidean.Scalar(scalingFactor * Weight);
    }

    /// <summary>Returns the subspace as a Geometric Algebra vector, with coefficients taken from the basis-index dictionary.</summary>
    /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Vector ToVGaVector(double scalingFactor = 1d)
    {
        if (!IsVector()) throw new InvalidOperationException();
        return XGaFloat64Processor.Euclidean.Vector(GetGaBasisScalarDictionary(scalingFactor));
    }

    /// <summary>Returns the subspace as a Geometric Algebra bivector, with coefficients from the basis-index dictionary.</summary>
    /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Bivector ToVGaBivector(double scalingFactor = 1d)
    {
        if (!IsBivector()) throw new InvalidOperationException();
        return XGaFloat64Processor.Euclidean.Bivector(GetGaBasisScalarDictionary(scalingFactor));
    }

    /// <summary>Returns the subspace as a Geometric Algebra k-vector of its own grade.</summary>
    /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64KVector ToVGaKVector(double scalingFactor = 1d)
    {
        return XGaFloat64Processor.Euclidean.KVector(Grade, GetGaBasisScalarDictionary(scalingFactor));
    }

    /// <summary>Returns the subspace as a general graded multivector.</summary>
    /// <param name="scalingFactor">An extra real factor applied to the coefficients.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64GradedMultivector ToVGaMultivector(double scalingFactor = 1d) => ToVGaKVector(scalingFactor).ToGradedMultivector();

    /// <summary>
    /// The n × n matrix of a bivector (a 2-dimensional subspace), B = w·(u vᵀ − v uᵀ), where u and v are the two
    /// basis vectors. Throws if the subspace does not have dimension 2.
    /// </summary>
    public RealMatrix GetBivectorMatrix()
    {
        var n = SpaceDimensions;
        if (SubspaceDimensions != 2)
            throw new InvalidOperationException("Bivector matrix extraction is strictly defined for 2-dimensional subspaces (planes).");

        var u = BasisMatrix.Column(0);
        var v = BasisMatrix.Column(1);
        var bivectorMatrix = new DenseMatrix(n, n);

        var uArr = (u as DenseVector)?.Values;
        var vArr = (v as DenseVector)?.Values;

        // Fill the antisymmetric matrix entry by entry, using the raw arrays when they are available.
        if (uArr != null && vArr != null)
        {
            for (var r = 0; r < n; r++)
            {
                var u_r = uArr[r];
                var v_r = vArr[r];
                for (var c = 0; c < n; c++)
                    bivectorMatrix[r, c] = u_r * vArr[c] - v_r * uArr[c];
            }
        }
        else
        {
            for (var r = 0; r < n; r++)
            {
                for (var c = 0; c < n; c++)
                    bivectorMatrix[r, c] = u[r] * v[c] - v[r] * u[c];
            }
        }

        // Apply the weight when it differs from one.
        if (Math.Abs(Weight - 1.0) > Tolerances.Zero)
            bivectorMatrix.Multiply(Weight, bivectorMatrix);

        return bivectorMatrix;
    }

    /// <summary>
    /// Geometric algebra reversion: multiplies the blade by (−1)^(k(k−1)/2), where k is the grade, and by scalar.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaReverse(double scalar = 1d) =>
        SubspaceDimensions.ReverseIsNegativeOfGrade() ? Times(-scalar) : Times(scalar);

    /// <summary>
    /// Grade involution: multiplies the blade by (−1)^k, where k is the grade, and by scalar.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaGradeInvolution(double scalar = 1d) =>
        SubspaceDimensions.GradeInvolutionIsNegativeOfGrade() ? Times(-scalar) : Times(scalar);

    /// <summary>
    /// Clifford conjugation: multiplies the blade by (−1)^(k(k+1)/2), where k is the grade, and by scalar.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaCliffordConjugate(double scalar = 1d) =>
        SubspaceDimensions.CliffordConjugateIsNegativeOfGrade() ? Times(-scalar) : Times(scalar);

    /// <summary>
    /// Hermitian conjugate. The reversion is adjusted by the sign of det G, which is +1 for the identity metric, so the
    /// Hermitian conjugate is the reversion times the scalar.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaHermitianConjugate(double scalar = 1d) => GaReverse(scalar);

    /// <summary>
    /// Geometric inverse A⁻¹ = Ã / |A|² = Ã / w², where Ã is the reversion.
    /// Throws if the scalar is not finite or if w² is zero or not finite.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaInverse(double scalar = 1d)
    {
        var denominator = MagnitudeSquared();
        return scalar.IsValid() && denominator.IsValid() && !denominator.IsZero()
            ? GaReverse(scalar / denominator)
            : throw new InvalidOperationException();
    }

    /// <summary>
    /// Hermitian inverse, the Hermitian conjugate divided by the Hermitian norm squared. For the identity metric it
    /// equals <see cref="GaInverse"/>. Throws if w² is zero or not finite.
    /// </summary>
    /// <param name="scalar">An extra real factor applied to the result.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaHermitianInverse(double scalar = 1d) => GaInverse(scalar);

    /// <summary>
    /// Undual (contraction onto the pseudoscalar): A⌋I = (−1)^(k(k−1)/2)·⋆A, where ⋆ is the Grassmann Hodge dual. For
    /// the identity metric the outermorphism of M is the identity, so no metric image is formed.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor applied to the result.</param>
    public GrassmannSubspace GaUndual(double scalingFactor = 1.0)
    {
        var scale = SubspaceDimensions.ReverseIsNegativeOfGrade() ? -scalingFactor : scalingFactor;
        return HodgeDual(scale);
    }

    /// <summary>
    /// Dual A·I⁻¹, the undual scaled by the inverse pseudoscalar weight ±1. The pseudoscalar of the identity metric is
    /// always invertible.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor applied to the result.</param>
    public GrassmannSubspace GaDual(double scalingFactor = 1.0)
        => GaUndual(BaseGrassmannSpace.InversePseudoscalarWeight() * scalingFactor);

    /// <summary>
    /// Exponential of a 2-blade B = w·(u ∧ v), returned as the pair (scalar part, bivector part) of exp(B). For the
    /// identity metric B² = −w², so exp(B) = cos|w| + (sin|w| / |w|)·B. The ratio is evaluated as sinc|w|, which is
    /// accurate for every weight including zero. Throws if the subspace is not a bivector.
    /// </summary>
    public (double Scalar, GrassmannSubspace Blade) GaExp()
    {
        if (SubspaceDimensions != 2) throw new InvalidOperationException("Not a 2-blade");

        var alpha = Math.Abs(Weight);
        return (Math.Cos(alpha), Times(QuadraticSpacesUtils.Sinc(alpha)));
    }

    /// <summary>
    /// Outer product A ∧ B. A scalar operand only multiplies the other operand's weight; otherwise the result is the
    /// direct sum of the two blades (wedge product).
    /// </summary>
    /// <param name="other">The second operand.</param>
    public GrassmannSubspace GaOp(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (SubspaceDimensions == 0) return other.Times(Weight);
        if (other.SubspaceDimensions == 0) return Times(other.Weight);

        return DirectSum(other);
    }

    /// <summary>Scalar product A * B, returned as a scalar subspace of the inner product value.</summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaSp(GrassmannSubspace other) => BaseGrassmannSpace.Scalar(InnerProduct(other));

    /// <summary>Left contraction A⌋B, as a subspace. See LeftContraction.</summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaLcp(GrassmannSubspace other) => LeftContraction(other);

    /// <summary>Right contraction A⌊B, as a subspace. See RightContraction.</summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaRcp(GrassmannSubspace other) => RightContraction(other);

    /// <summary>Symmetric inner product (fat dot product), as a subspace. See SymmetricInnerProduct.</summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace GaFdp(GrassmannSubspace other) => SymmetricInnerProduct(other);

    /// <summary>
    /// Scalar product A*B = (−1)^(k(k−1)/2)·w_A·w_B·det(QAᵀQB). Returns zero if the grades differ. For the same object
    /// det(QᵀQ) = 1, so the result equals Squared() exactly.
    /// </summary>
    /// <param name="other">The second subspace.</param>
    public double InnerProduct(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var k = SubspaceDimensions;
        if (k != other.SubspaceDimensions) return 0.0;
        if (k == 0) return Weight * other.Weight;

        var value = ReferenceEquals(this, other)
            ? Weight * Weight
            : WeightedDeterminant(Weight, other.Weight, GetCrossGramMatrix(other).GetSquareMatrixDeterminantData(Tolerances.Zero));

        return k.ReverseIsNegativeOfGrade() ? -value : value;
    }

    /// <summary>
    /// Symmetric inner product (fat dot product): the left contraction when this grade is at most the other grade,
    /// and the right contraction otherwise.
    /// </summary>
    /// <param name="other">The second operand.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace SymmetricInnerProduct(GrassmannSubspace other)
    {
        return SubspaceDimensions <= other.SubspaceDimensions
            ? LeftContraction(other)
            : RightContraction(other);
    }

    /// <summary>
    /// Left contraction A⌋B of this blade with another. The result is the part of B orthogonal to A, with weight
    /// w_A·w_B·det U·det V·(−1)^(r(r−1)/2)·Π σᵢ, where C = QAᵀQB = U Σ Vᵀ and r = grade of A. Returns the scalar
    /// zero if grade A exceeds grade B, and the scalar product if the grades are equal.
    /// The significance threshold is Rank·max(σ₁, 1).
    /// </summary>
    /// <param name="subspace">The second operand B.</param>
    public GrassmannSubspace LeftContraction(GrassmannSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        var grA = SubspaceDimensions;
        var grB = subspace.SubspaceDimensions;

        if (grA > grB) return BaseGrassmannSpace.ScalarZero();
        if (grA == grB) return BaseGrassmannSpace.Scalar(InnerProduct(subspace));
        if (grA == 0) return subspace.Times(Weight);

        // Singular values of the cross-Gram matrix give the cosines of the principal angles between A and B.
        var svd = GetCrossGramMatrix(subspace).Svd(computeVectors: true);
        var threshold = Tolerances.Rank * Math.Max(svd.S[0], 1.0);

        // A must be fully contained: all grA singular values must be significant.
        var significant = new List<double>(grA);
        for (var i = 0; i < svd.S.Count; i++)
            if (svd.S[i] > threshold) significant.Add(svd.S[i]);

        if (significant.Count < grA) return BaseGrassmannSpace.ScalarZero();

        // The magnitude is the product of the significant singular values, computed through logarithms.
        var magnitude = significant.GetProductViaLog();
        var compDim = grB - grA;
        var localBasis = new DenseMatrix(grB, compDim);
        for (var k = 0; k < compDim; k++)
            localBasis.SetColumn(k, svd.VT.Row(grA + k));

        // The result lives in B's basis, using the rows of Vᵀ that are not paired with A.
        var resultVectors = subspace.BasisMatrix * localBasis;

        // Combine the orientation signs of U and V with the reversion sign of A's grade.
        var signParity = svd.U.DeterminantSign(Tolerances.Zero) * svd.VT.DeterminantSign(Tolerances.Zero);
        var reverseSign = grA.ReverseIsNegativeOfGrade() ? -1.0 : 1.0;
        var finalSign = signParity * reverseSign;

        return BaseGrassmannSpace.Subspace(resultVectors, Weight * subspace.Weight * magnitude * finalSign, assumeOrthonormal: true);
    }

    /// <summary>
    /// Right contraction A⌊B of this blade with another. The result is the part of A orthogonal to B, with weight
    /// (−1)^(s(r−s))·(−1)^(s(s−1)/2)·w_A·w_B·det U·det V·Π σᵢ, where s is the grade of B, r is the grade of A, and
    /// C = QAᵀQB = U Σ Vᵀ. Returns the scalar zero if grade A is less than grade B, and the scalar product if the grades are equal.
    /// </summary>
    /// <param name="subspace">The second operand B.</param>
    public GrassmannSubspace RightContraction(GrassmannSubspace subspace)
    {
        ArgumentNullException.ThrowIfNull(subspace);

        var grA = SubspaceDimensions;
        var grB = subspace.SubspaceDimensions;

        if (grA < grB) return BaseGrassmannSpace.ScalarZero();
        if (grA == grB) return BaseGrassmannSpace.Scalar(InnerProduct(subspace));
        if (grB == 0) return Times(subspace.Weight);

        // Singular values of the cross-Gram matrix; all grB of them must be significant for B to lie in A.
        var svd = GetCrossGramMatrix(subspace).Svd(computeVectors: true);
        var threshold = Tolerances.Rank * Math.Max(svd.S[0], 1.0);

        var significant = new List<double>(grB);
        for (var i = 0; i < svd.S.Count; i++)
            if (svd.S[i] > threshold) significant.Add(svd.S[i]);

        if (significant.Count < grB) return BaseGrassmannSpace.ScalarZero();

        // The result is spanned by the columns of U that are not paired with B.
        var magnitude = significant.GetProductViaLog();
        var resultDim = grA - grB;
        var localBasis = new DenseMatrix(grA, resultDim);
        for (var k = 0; k < resultDim; k++)
            localBasis.SetColumn(k, svd.U.Column(grB + k));

        var resultVectors = BasisMatrix * localBasis;

        // Combine the orientation signs with the grade-dependent swap sign and the reversion sign of B.
        var signParity = svd.U.DeterminantSign(Tolerances.Zero) * svd.VT.DeterminantSign(Tolerances.Zero);
        var gradeSignSwap = (grB * (grA - grB)) % 2 != 0 ? -1.0 : 1.0;
        var reverseSign = grB.ReverseIsNegativeOfGrade() ? -1.0 : 1.0;
        var finalSign = signParity * gradeSignSwap * reverseSign;

        return BaseGrassmannSpace.Subspace(resultVectors, Weight * subspace.Weight * magnitude * finalSign, assumeOrthonormal: true);
    }

    /// <summary>
    /// Left contraction of this blade by a vector v: v⌋A.
    /// </summary>
    /// <param name="v">The vector to contract with.</param>
    public GrassmannSubspace VectorLeftContraction(RealVector v)
        => VectorContraction(v, right: false);

    /// <summary>
    /// Right contraction of this blade by a vector v: A⌊v = (−1)^(k−1)·v⌋A.
    /// </summary>
    /// <param name="v">The vector to contract with.</param>
    public GrassmannSubspace VectorRightContraction(RealVector v)
        => VectorContraction(v, right: true);

    /// <summary>
    /// Applies the linear map given by an n×n matrix to the blade (outermorphism): the basis becomes M·Q. If the
    /// image loses rank, the result is the zero blade.
    /// </summary>
    /// <param name="mapMatrix">A square matrix of size equal to the space dimension.</param>
    public GrassmannSubspace MapUsing(RealMatrix mapMatrix)
    {
        ArgumentNullException.ThrowIfNull(mapMatrix);

        if (mapMatrix.RowCount != SpaceDimensions || mapMatrix.ColumnCount != SpaceDimensions)
            throw new ArgumentException("Map matrix must be square and match the space dimensions.", nameof(mapMatrix));

        return FromLinearImage(mapMatrix * BasisMatrix, Weight);
    }

    /// <summary>
    /// Applies the CGA musical-isomorphism map. The map acts only on the two Minkowski coordinates of a Minkowski
    /// space; a Grassmann space has none, so the subspace is returned unchanged.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace MapUsingCGaMusicalIsomorphism() => this;

    /// <summary>
    /// Rotates the basis by a sequence of rotation planes. The result is the blade spanned by the rotated basis,
    /// with the same weight.
    /// </summary>
    /// <param name="rotationPlanes">The rotation planes applied in order.</param>
    public GrassmannSubspace RotateUsing(IEnumerable<RotationPlane> rotationPlanes)
    {
        ArgumentNullException.ThrowIfNull(rotationPlanes);

        var rotatedBasis = rotationPlanes.RotateColumns(BasisMatrix);
        return BaseGrassmannSpace.Subspace(rotatedBasis, Weight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Applies the linear map that sets the first k coordinates of every basis vector to zero. The result is the
    /// outermorphism image of the blade. A scalar is unchanged, and a rank loss gives the zero blade.
    /// </summary>
    /// <param name="k">The number of leading coordinates to zero.</param>
    public GrassmannSubspace ZeroOutFirstRows(int k)
    {
        var n = SpaceDimensions;
        var m = SubspaceDimensions;

        if (k <= 0 || m == 0) return this;
        if (k >= n) return BaseGrassmannSpace.ScalarZero();

        // Copy coordinates k…n−1 of each column into a fresh basis; the first k coordinates stay zero.
        var newBasis = new DenseMatrix(n, m);
        var newValues = newBasis.Values;
        var oldValues = BasisValues;

        for (var c = 0; c < m; c++)
        {
            var offset = c * n + k;
            Array.Copy(oldValues, offset, newValues, offset, n - k);
        }

        return FromLinearImage(newBasis, Weight);
    }

    /// <summary>
    /// Applies the linear map that sets the last k coordinates of every basis vector to zero. The result is the
    /// outermorphism image of the blade. A scalar is unchanged, and a rank loss gives the zero blade.
    /// </summary>
    /// <param name="k">The number of trailing coordinates to zero.</param>
    public GrassmannSubspace ZeroOutLastRows(int k)
    {
        var n = SpaceDimensions;
        var m = SubspaceDimensions;

        if (k <= 0 || m == 0) return this;
        if (k >= n) return BaseGrassmannSpace.ScalarZero();

        // Copy the first n−k coordinates of each column; the last k coordinates stay zero.
        var newBasis = new DenseMatrix(n, m);
        var newValues = newBasis.Values;
        var oldValues = BasisValues;

        for (var c = 0; c < m; c++)
            Array.Copy(oldValues, c * n, newValues, c * n, n - k);

        return FromLinearImage(newBasis, Weight);
    }

    /// <summary>
    /// Computes Qᵀ·X, a k × m matrix whose entry (i, j) is the inner product qᵢ·xⱼ.
    /// </summary>
    /// <param name="columns">The n × m matrix X of vectors.</param>
    public RealMatrix GetMetricCrossMatrix(RealMatrix columns)
    {
        ArgumentNullException.ThrowIfNull(columns);

        var n = SpaceDimensions;
        if (columns.RowCount != n)
            throw new ArgumentException("Row count must match the space dimensions.", nameof(columns));

        var k = SubspaceDimensions;
        var m = columns.ColumnCount;
        if (k == 0 || m == 0)
            return new DenseMatrix(k, m);

        return QuadraticSpacesUtils.CrossProduct(
            BasisValues, k,
            QuadraticSpacesUtils.ColumnMajorValuesOf(columns), m, n
        );
    }

    /// <summary>
    /// Computes Qᵀ·v, the coordinates of the orthogonal projection of v in the basis Q.
    /// </summary>
    /// <param name="vector">The vector v in ℝⁿ.</param>
    public RealVector GetMetricCrossVector(RealVector vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        var n = SpaceDimensions;
        if (vector.Count != n)
            throw new ArgumentException("Vector dimension must match the space dimensions.", nameof(vector));

        var k = SubspaceDimensions;
        var result = new DenseVector(k);
        var r = result.Values;
        var x = QuadraticSpacesUtils.ValuesOf(vector);
        var q = BasisValues.AsSpan();

        for (var i = 0; i < k; i++)
            r[i] = QuadraticSpacesUtils.Dot(q.Slice(i * n, n), x);

        return result;
    }

    /// <summary>
    /// Cross-Gram matrix QAᵀ·QB between this subspace and another. For the same object it is the k × k identity.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public RealMatrix GetCrossGramMatrix(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return ReferenceEquals(this, other)
            ? IdentityOfOrder(SubspaceDimensions)
            : GetMetricCrossMatrix(other.BasisMatrix);
    }

    /// <summary>
    /// Orthogonal projection of each column of the given matrix onto this subspace: P·X = Q·(QᵀX). The identity map
    /// for k = n and the zero map for k = 0.
    /// </summary>
    /// <param name="columnVectors">The n × m matrix whose columns are projected.</param>
    public RealMatrix ProjectColumnVectors(RealMatrix columnVectors)
    {
        ArgumentNullException.ThrowIfNull(columnVectors);

        var n = SpaceDimensions;
        if (columnVectors.RowCount != n)
            throw new ArgumentException("Row count must match the space dimensions.", nameof(columnVectors));

        var k = SubspaceDimensions;
        if (k == 0) return new DenseMatrix(n, columnVectors.ColumnCount);
        if (k == n) return DenseMatrix.OfMatrix(columnVectors);

        return BasisMatrix * GetMetricCrossMatrix(columnVectors);
    }

    /// <summary>
    /// Orthogonal projection of a vector onto this subspace: P·v = Q·(Qᵀv). Returns a copy of v if k = n and the zero
    /// vector if k = 0.
    /// </summary>
    /// <param name="projectedVector">The vector to project.</param>
    public RealVector ProjectVector(RealVector projectedVector)
    {
        ArgumentNullException.ThrowIfNull(projectedVector);

        var n = SpaceDimensions;
        if (projectedVector.Count != n)
            throw new ArgumentException("Vector dimension must match the space dimensions.", nameof(projectedVector));

        var k = SubspaceDimensions;
        if (k == 0) return new DenseVector(n);
        if (k == n) return DenseVector.OfVector(projectedVector);

        return BasisMatrix * GetMetricCrossVector(projectedVector);
    }

    /// <summary>
    /// Projects another subspace onto this one: the blade with basis P·Q_other and the weight of the projected subspace.
    /// </summary>
    /// <param name="projectedSubspace">The subspace to project.</param>
    public GrassmannSubspace ProjectSubspace(GrassmannSubspace projectedSubspace)
    {
        ArgumentNullException.ThrowIfNull(projectedSubspace);
        return FromLinearImage(ProjectColumnVectors(projectedSubspace.BasisMatrix), projectedSubspace.Weight);
    }

    /// <summary>
    /// Rejection of another subspace from this one: the component of the rejected subspace orthogonal to this
    /// subspace, computed as (I − P)·Q_rejected.
    /// </summary>
    /// <param name="rejectedSubspace">The subspace to reject.</param>
    public GrassmannSubspace RejectSubspace(GrassmannSubspace rejectedSubspace)
    {
        ArgumentNullException.ThrowIfNull(rejectedSubspace);

        var rejected = rejectedSubspace.BasisMatrix - ProjectColumnVectors(rejectedSubspace.BasisMatrix);
        return FromLinearImage(rejected, rejectedSubspace.Weight);
    }

    /// <summary>
    /// The rejection of a vector from the subspace, v − P·v. A rejection with negligible length, relative to ‖v‖,
    /// is replaced by the zero vector.
    /// </summary>
    /// <param name="vector">The vector to reject.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector RejectVector(RealVector vector)
    {
        var projection = ProjectVector(vector);
        var rejection = vector - projection;

        return rejection.L2Norm() < Tolerances.Geometric * vector.L2Norm()
            ? new DenseVector(vector.Count)
            : rejection;
    }

    /// <summary>
    /// Coordinates of a world-space vector in the subspace's basis: Qᵀ·x. The vector must have the space dimension.
    /// </summary>
    /// <param name="worldVector">The vector in ℝⁿ.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector ToLocalCoordinates(RealVector worldVector)
    {
        if (worldVector.Count != SpaceDimensions)
            throw new ArgumentException("Local vector dimension must match subspace dimension.");
        return BasisMatrix.TransposeThisAndMultiply(worldVector);
    }

    /// <summary>
    /// The world-space vector Q·c with local coordinates c. The coordinate vector must have length k.
    /// </summary>
    /// <param name="localVector">The coordinates c in the subspace basis.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector ToWorldCoordinates(RealVector localVector)
    {
        if (localVector.Count != SubspaceDimensions)
            throw new ArgumentException("Local vector dimension must match subspace dimension.");
        return BasisMatrix * localVector;
    }

    /// <summary>
    /// The n × n orthogonal projector P = Q·Qᵀ onto this subspace, computed exactly symmetric. The zero matrix for
    /// k = 0, and the identity for k = n.
    /// </summary>
    public RealMatrix GetProjectionMatrix()
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;

        if (k == 0) return new DenseMatrix(n, n);
        if (k == n) return DenseMatrix.CreateIdentity(n);

        return QuadraticSpacesUtils.SymmetricOuterGram(BasisValues, n, k);
    }

    /// <summary>
    /// Reflection of a vector in this subspace: R·v = 2·P·v − v, where P is the orthogonal projection.
    /// </summary>
    /// <param name="vector">The vector to reflect.</param>
    public RealVector ReflectVector(RealVector vector)
    {
        var projected = ProjectVector(vector);
        projected.Multiply(2.0, projected);
        projected.Subtract(vector, projected);
        return projected;
    }

    /// <summary>
    /// Reflection applied to each column of a matrix: R·X = 2·P·X − X.
    /// </summary>
    /// <param name="columnVectors">The matrix whose columns are reflected.</param>
    public RealMatrix ReflectColumnVectors(RealMatrix columnVectors)
    {
        var projected = ProjectColumnVectors(columnVectors);
        projected.Multiply(2.0, projected);
        projected.Subtract(columnVectors, projected);
        return projected;
    }

    /// <summary>
    /// Reflection of another subspace in this one: the image of its basis under R = 2P − I.
    /// </summary>
    /// <param name="reflectedSubspace">The subspace to reflect.</param>
    public GrassmannSubspace ReflectSubspace(GrassmannSubspace reflectedSubspace)
    {
        ArgumentNullException.ThrowIfNull(reflectedSubspace);
        return FromLinearImage(ReflectColumnVectors(reflectedSubspace.BasisMatrix), reflectedSubspace.Weight);
    }

    /// <summary>
    /// Reflection of this subspace in a mirror subspace. Equivalent to mirror.ReflectSubspace(this).
    /// </summary>
    /// <param name="mirrorSubspace">The mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace ReflectInSubspace(GrassmannSubspace mirrorSubspace) => mirrorSubspace.ReflectSubspace(this);

    /// <summary>
    /// Reflection in the hyperplane whose normal is n: this subspace is mapped by x ↦ x − 2(n̂ᵀx)·n̂, with n̂ = n/‖n‖.
    /// Throws if n is zero or not finite.
    /// </summary>
    /// <param name="normalVector">The normal vector n.</param>
    public GrassmannSubspace ReflectInHyperPlane(RealVector normalVector)
        => SubtractNormalComponent(normalVector, 2.0);

    /// <summary>
    /// Projection onto the hyperplane orthogonal to n: x ↦ x − (n̂ᵀx)·n̂, with n̂ = n/‖n‖. Throws if n is zero or not finite.
    /// </summary>
    /// <param name="normalVector">The normal vector n.</param>
    public GrassmannSubspace ProjectOnHyperPlane(RealVector normalVector)
        => SubtractNormalComponent(normalVector, 1.0);

    /// <summary>
    /// Subtracts factor·n̂·(n̂ᵀqⱼ) from every basis column qⱼ, where n̂ = n/‖n‖ is computed with the overflow-safe norm.
    /// For the identity metric only the zero vector is null, so no metric null test is needed, and working with the
    /// unit normal avoids forming ‖n‖², which could overflow or underflow.
    /// </summary>
    /// <param name="normalVector">The normal vector n.</param>
    /// <param name="factor">2 for reflection, 1 for projection.</param>
    public GrassmannSubspace SubtractNormalComponent(RealVector normalVector, double factor)
    {
        ArgumentNullException.ThrowIfNull(normalVector);

        var n = SpaceDimensions;
        if (normalVector.Count != n)
            throw new ArgumentException("Vector dimension must match ambient space dimension.", nameof(normalVector));

        var normal = QuadraticSpacesUtils.ValuesOf(normalVector);
        var norm = QuadraticSpacesUtils.SafeNorm(normal);
        if (!(norm > 0.0) || !double.IsFinite(norm))
            throw new ArgumentException("Normal vector must be non-zero and finite.", nameof(normalVector));

        var unit = new double[n];
        for (var i = 0; i < n; i++)
            unit[i] = normal[i] / norm;

        var result = DenseMatrix.OfMatrix(BasisMatrix);
        var values = result.Values;

        for (var j = 0; j < SubspaceDimensions; j++)
        {
            var column = values.AsSpan(j * n, n);
            var s = factor * QuadraticSpacesUtils.Dot(unit, column);
            if (s == 0.0) continue;

            for (var i = 0; i < n; i++)
                column[i] -= s * unit[i];
        }

        return FromLinearImage(result, Weight);
    }

    /// <summary>
    /// The n × n reflection matrix R = 2P − I, where P is the orthogonal projector onto this subspace.
    /// </summary>
    public RealMatrix GetReflectionMatrix()
    {
        var reflection = GetProjectionMatrix();
        reflection.Multiply(2.0, reflection);

        // Subtract the identity from the diagonal to form 2P − I.
        var values = ((DenseMatrix)reflection).Values;
        var n = SpaceDimensions;
        for (var i = 0; i < n; i++)
            values[i * n + i] -= 1.0;

        return reflection;
    }

    /// <summary>
    /// Reflection in an outer-product null space (OPNS) mirror. Uses the same map as ReflectInSubspace.
    /// </summary>
    /// <param name="mirrorSubspace">The OPNS mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace OpnsReflectInOpnsSubspace(GrassmannSubspace mirrorSubspace) => mirrorSubspace.ReflectSubspace(this);

    /// <summary>
    /// Reflection of an OPNS subspace in an inner-product null space (IPNS) mirror. The result is negated when the
    /// grade k of this subspace is odd, to account for the convention change between the two representations.
    /// </summary>
    /// <param name="mirrorSubspace">The IPNS mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace OpnsReflectInIpnsSubspace(GrassmannSubspace mirrorSubspace)
    {
        var result = mirrorSubspace.ReflectSubspace(this);
        var correctionExponent = SubspaceDimensions;
        return correctionExponent % 2 != 0 ? result.Negative() : result;
    }

    /// <summary>
    /// Reflection of an IPNS subspace in an OPNS mirror. The result is negated when a + n is odd, where a is the grade
    /// of the mirror and n is the space dimension.
    /// </summary>
    /// <param name="mirrorSubspace">The OPNS mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace IpnsReflectInOpnsSubspace(GrassmannSubspace mirrorSubspace)
    {
        var result = mirrorSubspace.ReflectSubspace(this);
        var a = mirrorSubspace.SubspaceDimensions;
        var n = SpaceDimensions;
        var correctionExponent = a + n;
        return correctionExponent % 2 != 0 ? result.Negative() : result;
    }

    /// <summary>
    /// Reflection of an IPNS subspace in an IPNS mirror. The result is negated when d + y is odd, where d is the grade
    /// of the mirror and y is the grade of this subspace.
    /// </summary>
    /// <param name="mirrorSubspace">The IPNS mirror subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace IpnsReflectInIpnsSubspace(GrassmannSubspace mirrorSubspace)
    {
        var result = mirrorSubspace.ReflectSubspace(this);
        var y = SubspaceDimensions;
        var d = mirrorSubspace.SubspaceDimensions;
        var correctionExponent = d + y;
        return correctionExponent % 2 != 0 ? result.Negative() : result;
    }

    /// <summary>
    /// Computes the Grassmann Hodge dual data, which are a weight and a basis for the orthogonal complement. It uses
    /// Householder QR on the basis. The reflections give R and the accumulated reflectors V, from which the complement
    /// basis is formed by applying the reflections in reverse order to the trailing standard vectors. The weight is
    /// adjusted by the product of the signs of diag(R) and the parity of the reflections, which fixes the orientation.
    /// A scalar gives the identity (the full complement), and a pseudoscalar gives the zero basis.
    /// </summary>
    public (double weight, RealMatrix basisMatrix) GetHodgeDualData()
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;

        if (k == 0) return (Weight, RealMatrix.Build.DenseIdentity(n));
        if (k == n)
        {
            var detSign = BasisMatrix.DeterminantSign(Tolerances.Zero);
            return (Weight * detSign, RealMatrix.Build.Dense(n, 0));
        }

        // Householder reduction of a copy of the basis to upper-triangular form R, storing each reflector in vMatrix.
        var rMatrix = BasisMatrix.Clone();
        var vMatrix = RealMatrix.Build.Dense(n, k);
        var reflectionApplied = new bool[k];
        var reflectionParity = 1.0;

        for (var i = 0; i < k; i++)
        {
            var normSq = 0.0;
            for (var r = i; r < n; r++) normSq += rMatrix[r, i] * rMatrix[r, i];
            var normX = Math.Sqrt(normSq);

            if (normX <= Tolerances.Zero) { reflectionApplied[i] = false; continue; }

            // Build the Householder vector v = x + sign(x₁)·‖x‖·e₁, with the sign chosen to avoid cancellation.
            var u1 = rMatrix[i, i];
            var tau = u1 >= 0.0 ? normX : -normX;
            var v1 = u1 + tau;

            vMatrix[i, i] = v1;
            var vNormSq = v1 * v1;

            for (var r = i + 1; r < n; r++)
            {
                var val = rMatrix[r, i];
                vMatrix[r, i] = val;
                vNormSq += val * val;
            }

            // Normalize the reflector and apply the reflection I − 2vvᵀ to the remaining columns.
            var vNorm = Math.Sqrt(vNormSq);
            for (var r = i; r < n; r++) vMatrix[r, i] /= vNorm;

            for (var c = i; c < k; c++)
            {
                var dot = 0.0;
                for (var r = i; r < n; r++) dot += vMatrix[r, i] * rMatrix[r, c];

                var twoDot = 2.0 * dot;
                for (var r = i; r < n; r++) rMatrix[r, c] -= twoDot * vMatrix[r, i];

                // The reflection zeros the entries below the diagonal in column i.
                if (c == i)
                {
                    for (var r = i + 1; r < n; r++) rMatrix[r, c] = 0.0;
                }
            }

            reflectionApplied[i] = true;
            reflectionParity *= -1.0;
        }

        // The complement basis starts as the trailing standard vectors e_{k+1},…,e_n.
        var dualDim = n - k;
        var basisMatrix = RealMatrix.Build.Dense(n, dualDim);
        for (var j = 0; j < dualDim; j++) basisMatrix[k + j, j] = 1.0;

        // Apply the reflections in reverse order, which maps the trailing vectors to the orthogonal complement.
        for (var i = k - 1; i >= 0; i--)
        {
            if (!reflectionApplied[i]) continue;

            for (var c = 0; c < dualDim; c++)
            {
                var dot = 0.0;
                for (var r = i; r < n; r++) dot += vMatrix[r, i] * basisMatrix[r, c];

                var twoDot = 2.0 * dot;
                for (var r = i; r < n; r++) basisMatrix[r, c] -= twoDot * vMatrix[r, i];
            }
        }

        // The orientation of the complement is determined by the reflection parity and the signs of diag(R).
        var rSign = 1.0;
        for (var i = 0; i < k; i++) rSign *= Math.Sign(rMatrix[i, i]);

        var finalOrientationSign = Math.Sign(reflectionParity * rSign);
        return (Weight * finalOrientationSign, basisMatrix);
    }

    /// <summary>
    /// Orthogonal complement {x : Qᵀx = 0}, with the weight newScale. The basis is the Hodge-dual basis, oriented so
    /// that the matrix [Q, complement] has positive determinant. Returns the pseudoscalar for a scalar and the scalar
    /// for the pseudoscalar.
    /// </summary>
    /// <param name="newScale">The weight of the complement.</param>
    public GrassmannSubspace Complement(double newScale = 1.0)
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;

        if (k == 0) return BaseGrassmannSpace.Pseudoscalar(newScale);
        if (k == n) return BaseGrassmannSpace.Scalar(newScale);

        var (_, complementBasis) = GetHodgeDualData();
        var basis = DenseMatrix.OfMatrix(complementBasis);

        // Fix the orientation: if [Q, complement] has negative determinant, negate the complement's first column.
        var total = BasisMatrix.Append(basis);
        if (total.DeterminantSign(Tolerances.Zero).IsNegative)
        {
            var values = basis.Values;
            for (var i = 0; i < n; i++) values[i] = -values[i];
        }

        return BaseGrassmannSpace.Subspace(basis, newScale, assumeOrthonormal: true);
    }

    /// <summary>
    /// Hodge dual of the blade with respect to the Grassmann structure. Returns the basis of the orthogonal complement,
    /// with the weight adjusted by the sign of the orientation. A scalar gives the pseudoscalar, and the pseudoscalar
    /// gives a scalar equal to its sign.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor applied to the result.</param>
    public GrassmannSubspace HodgeDual(double scalingFactor = 1)
    {
        var k = SubspaceDimensions;
        var n = SpaceDimensions;

        if (k == 0) return BaseGrassmannSpace.Pseudoscalar(Weight * scalingFactor);
        if (k == n) return BaseGrassmannSpace.Scalar(Weight * scalingFactor * BasisMatrix.DeterminantSign(Tolerances.Zero));

        var (weight, basisMatrix) = GetHodgeDualData();
        return BaseGrassmannSpace.Subspace(basisMatrix, weight * scalingFactor, true);
    }

    /// <summary>
    /// Hodge undual: the Hodge dual with an extra sign. The sign is −1 exactly when k is odd and n is even, and +1 otherwise.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor applied to the result.</param>
    public GrassmannSubspace HodgeUndual(double scalingFactor = 1)
    {
        var n = SpaceDimensions;
        var k = SubspaceDimensions;
        var sign = 1 - ((k & ~n & 1) << 1);
        return HodgeDual(scalingFactor * sign);
    }

    /// <summary>
    /// Join A ∨ B: the span of the two subspaces, returned with unit weight. If one operand is a scalar, the other
    /// is returned with unit weight. If the combined vectors are linearly dependent, the span has smaller dimension,
    /// and the join is computed from that span.
    /// </summary>
    /// <param name="other">The second subspace.</param>
    public GrassmannSubspace Join(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var dimA = SubspaceDimensions;
        var dimB = other.SubspaceDimensions;
        var n = SpaceDimensions;

        if (dimA == 0 && dimB == 0) return BaseGrassmannSpace.Scalar(1.0);
        if (dimA == 0) return other.WithWeight(1.0);
        if (dimB == 0) return WithWeight(1.0);

        // Stack the two bases side by side and extract the span of their columns.
        var combinedBasis = new DenseMatrix(n, dimA + dimB);
        Array.Copy(BasisValues, 0, combinedBasis.Values, 0, n * dimA);
        Array.Copy(other.BasisValues, 0, combinedBasis.Values, n * dimA, n * dimB);

        var span = BaseGrassmannSpace.Subspace(combinedBasis);
        return span.SubspaceDimensions == 0 ? BaseGrassmannSpace.Scalar(1.0) : span.WithWeight(1.0);
    }

    /// <summary>Union, a synonym for Join.</summary>
    /// <param name="other">The second subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Union(GrassmannSubspace other) => Join(other);

    /// <summary>
    /// Meet A ∧ B (intersection): the subspace of vectors common to both. The singular value decomposition of the
    /// cross-Gram matrix QAᵀQB = U Σ Vᵀ is computed, and the singular values that are close to one identify the
    /// common directions. The intersection basis is QA·U restricted to those columns, returned with unit weight.
    /// Returns the scalar zero if either subspace is scalar or the intersection is trivial.
    /// </summary>
    /// <param name="other">The second subspace.</param>
    public GrassmannSubspace Meet(GrassmannSubspace other)
    {
        if (SubspaceDimensions == 0 || other.SubspaceDimensions == 0) return BaseGrassmannSpace.ScalarZero();

        // Singular values of QAᵀQB near 1 correspond to directions shared by both subspaces.
        var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
        var svd = crossGram.Svd();

        var commonIndices = new List<int>();
        for (var i = 0; i < svd.S.Count; i++)
        {
            if (svd.S[i] >= 1.0 - Tolerances.Rank)
                commonIndices.Add(i);
        }

        if (commonIndices.Count == 0) return BaseGrassmannSpace.ScalarZero();

        // Map the left singular vectors of the common directions back into the ambient space.
        var u = svd.U;
        var intersectionBasis = new DenseMatrix(SpaceDimensions, commonIndices.Count);

        for (var j = 0; j < commonIndices.Count; j++)
        {
            var colIdx = commonIndices[j];
            var vec = BasisMatrix * u.Column(colIdx);
            intersectionBasis.SetColumn(j, vec);
        }

        return BaseGrassmannSpace.Subspace(intersectionBasis, 1.0, true);
    }

    /// <summary>Intersection, a synonym for Meet.</summary>
    /// <param name="other">The second subspace.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace Intersection(GrassmannSubspace other) => Meet(other);

    /// <summary>
    /// Symmetric difference: the part of the join orthogonal to the meet. It is computed by projecting the join basis
    /// off the meet basis, QJ − QM·QMᵀ·QJ, and then extracting the span of the result. Returns the join if the meet is
    /// trivial, and the zero scalar if the two dimensions match.
    /// </summary>
    /// <param name="other">The second subspace.</param>
    public GrassmannSubspace SymmetricDifference(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var join = Join(other);
        var meet = Meet(other);

        if (meet.SubspaceDimensions == 0) return join;
        if (join.SubspaceDimensions == meet.SubspaceDimensions) return BaseGrassmannSpace.ScalarZero();

        var qJ = join.BasisMatrix;
        var qM = meet.BasisMatrix;
        var rejectionBasis = qJ - qM * qM.TransposeThisAndMultiply(qJ);

        var span = BaseGrassmannSpace.Subspace(rejectionBasis);
        return span.SubspaceDimensions == 0 ? BaseGrassmannSpace.ScalarZero() : span.WithWeight(1.0);
    }

    /// <summary>
    /// Direct sum (wedge) of this subspace with one other subspace. Delegates to the params overload.
    /// </summary>
    /// <param name="other">The subspace to wedge with.</param>
    public GrassmannSubspace DirectSum(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return DirectSum(new[] { other });
    }

    /// <summary>
    /// Wedge product A ∧ B₁ ∧ ⋯ ∧ B_m. The total dimension is the sum of the grades, and the weight is the product of
    /// the weights. If the total dimension exceeds the space dimension, or the spanning vectors are dependent, the
    /// result is the zero blade. The combined basis is the concatenation of the operands' bases.
    /// </summary>
    /// <param name="others">The subspaces to wedge with this one, in order.</param>
    public GrassmannSubspace DirectSum(params GrassmannSubspace[] others)
    {
        ArgumentNullException.ThrowIfNull(others);
        if (others.Length == 0) return this;

        var n = SpaceDimensions;
        var totalDim = SubspaceDimensions;
        var totalWeight = Weight;

        foreach (var other in others)
        {
            ArgumentNullException.ThrowIfNull(other);
            if (other.SpaceDimensions != n)
                throw new ArgumentException("All subspaces must belong to spaces of the same dimension.", nameof(others));

            totalDim += other.SubspaceDimensions;
            totalWeight *= other.Weight;
        }

        if (totalDim > n) return BaseGrassmannSpace.ScalarZero();

        // Concatenate the column-major bases of this subspace and each operand.
        var combinedBasis = new DenseMatrix(n, totalDim);
        var combined = combinedBasis.Values;
        var offset = n * SubspaceDimensions;
        Array.Copy(BasisValues, 0, combined, 0, offset);

        foreach (var other in others)
        {
            var length = n * other.SubspaceDimensions;
            Array.Copy(other.BasisValues, 0, combined, offset, length);
            offset += length;
        }

        // If the columns are dependent, the rank drops and the wedge is zero.
        var result = BaseGrassmannSpace.Subspace(combinedBasis, totalWeight, assumeOrthonormal: false);
        return result.SubspaceDimensions != totalDim ? BaseGrassmannSpace.ScalarZero() : result;
    }

    /// <summary>
    /// Reciprocal (inverse) blade A⁻¹ = (−1)^(k(k−1)/2)·A / w². The basis is kept and the weight becomes
    /// (−1)^(k(k−1)/2) / w. Throws if the weight is zero. The scalar case returns 1/w.
    /// </summary>
    public GrassmannSubspace GetReciprocalSubspace()
    {
        if (Weight == 0.0)
            throw new InvalidOperationException("Cannot compute the reciprocal of a zero subspace.");

        var k = SubspaceDimensions;
        if (k == 0) return BaseGrassmannSpace.Scalar(1.0 / Weight);

        var reverseSign = k.ReverseIsNegativeOfGrade() ? -1.0 : 1.0;

        return BaseGrassmannSpace.Subspace(BasisMatrix, reverseSign / Weight, assumeOrthonormal: true);
    }

    /// <summary>
    /// The reciprocal basis Q·G⁺, which for the orthonormal basis of the identity metric is a copy of Q.
    /// </summary>
    public RealMatrix GetReciprocalBasis()
        => BasisMatrix.Clone();

    /// <summary>
    /// The oriented Grassmann normal of a hyperplane (a subspace of dimension n − 1). It is the first column of the
    /// Hodge dual basis, scaled by the dual weight, so that the orientation matches the blade. Throws if the subspace
    /// is not a hyperplane.
    /// </summary>
    public RealVector GetGrassmannOrientedHyperplaneNormal()
    {
        if (SubspaceDimensions != SpaceDimensions - 1)
            throw new InvalidOperationException("Subspace must be a hyperplane (dimension n-1).");

        var (weight, basisMatrix) = GetHodgeDualData();
        return basisMatrix.Column(0) * weight;
    }

    /// <summary>
    /// Factors a subspace out of this blade: if A = B ∧ C, returns B. The subspace C must lie in A and have a
    /// non-zero weight. The method checks that C's basis is orthonormal with respect to the local coordinates,
    /// then builds a complementary basis by QR decomposition. The weight of the quotient is w_A / w_C, with
    /// orientation fixed by the determinant. Throws if C has higher dimension than A, or if C is not contained in A.
    /// </summary>
    /// <param name="subspace">The subspace C to factor out.</param>
    public GrassmannSubspace FactorOut(GrassmannSubspace subspace)
    {
        var k = SubspaceDimensions;
        var m = subspace.SubspaceDimensions;
        var n = BaseGrassmannSpace.Dimensions;

        // Factoring out a scalar only rescales the weight.
        if (m == 0)
        {
            var scalarWeight = subspace.Weight;
            if (Math.Abs(scalarWeight) <= Tolerances.Zero)
                throw new InvalidOperationException("Cannot factor out a zero-weight scalar.");
            return BaseGrassmannSpace.Subspace(BasisMatrix, Weight / scalarWeight, assumeOrthonormal: true);
        }

        if (m > k)
            throw new InvalidOperationException("Cannot factor out a subspace of higher dimension.");

        if (Math.Abs(subspace.Weight) <= Tolerances.Zero)
            throw new InvalidOperationException("Cannot factor out a zero-weight subspace.");

        // X = QAᵀQC holds the coordinates of C in the basis of A. Containment requires XᵀX = I.
        var X = Matrix<double>.Build.Dense(k, m);
        BasisMatrix.TransposeThisAndMultiply(subspace.BasisMatrix, X);

        var xtx = X.TransposeThisAndMultiply(X);
        for (var i = 0; i < m; i++)
        {
            for (var j = 0; j < m; j++)
            {
                var target = i == j ? 1.0 : 0.0;
                if (Math.Abs(xtx[i, j] - target) > Tolerances.Geometric)
                    throw new InvalidOperationException("The provided subspace is not completely contained within this subspace.");
            }
        }

        // Same dimension: the quotient is a scalar given by the ratio of weights and the orientation of X.
        if (m == k)
        {
            var parity = X.DeterminantSign(Tolerances.Zero);
            return BaseGrassmannSpace.Scalar(Weight / subspace.Weight * parity);
        }

        // Complete X to a k × k orthogonal frame; the remaining k − m columns give the coordinates of the quotient B.
        var qr = X.QR(QRMethod.Full);
        var dimA = k - m;
        var UA = qr.Q.SubMatrix(0, k, m, dimA);

        // Fix the orientation of the frame by the sign of det[UA, X].
        var combinedLocal = Matrix<double>.Build.Dense(k, k);
        combinedLocal.SetSubMatrix(0, 0, UA);
        combinedLocal.SetSubMatrix(0, dimA, X);

        if (combinedLocal.DeterminantSign(Tolerances.Zero).IsNegative)
        {
            for (var i = 0; i < k; i++)
                UA[i, 0] *= -1.0;
        }

        // Map the quotient coordinates back to the ambient space.
        var basisA = Matrix<double>.Build.Dense(n, dimA);
        BasisMatrix.Multiply(UA, basisA);

        var newWeight = Weight / subspace.Weight;
        return BaseGrassmannSpace.Subspace(basisA, newWeight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Factors a vector out of this blade: A = B ∧ v, where v must lie in the subspace. Containment is tested through
    /// the residual sin²θ ≤ Geometric, computed without cancellation. Throws if the vector is not in the subspace,
    /// if it is zero, or if the subspace is a scalar.
    /// </summary>
    /// <param name="v">The vector to factor out.</param>
    public GrassmannSubspace FactorOutVector(RealVector v)
    {
        ArgumentNullException.ThrowIfNull(v);

        if (v.Count != SpaceDimensions)
            throw new ArgumentException("Vector dimension must match the space dimensions.", nameof(v));

        if (SubspaceDimensions == 0)
            throw new InvalidOperationException("Cannot factor a vector out of a scalar subspace.");

        var vNorm = QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(v));
        if (!(vNorm > Tolerances.Zero))
            throw new InvalidOperationException("Cannot factor out a zero vector.");

        // Coordinates x = QᵀV; the residual v − Qx measures how far v lies outside the subspace.
        var x = BasisMatrix.TransposeThisAndMultiply(v);
        var sine = (v - BasisMatrix * x).L2Norm() / vNorm;
        if (sine * sine > Tolerances.Geometric)
            throw new InvalidOperationException("Vector v is not contained in this subspace. The decomposition A = B ∧ v has no exact solution.");

        return FactorOutLocalVector(x);
    }

    /// <summary>
    /// Factors out the orthogonal projection of a vector: A = B ∧ (P·v), where P = Q·Qᵀ. The coordinates of P·v in the
    /// basis are Qᵀv. Throws if the subspace is a scalar, or if the projection is zero.
    /// </summary>
    /// <param name="v">The vector whose projection is factored out.</param>
    public GrassmannSubspace FactorOutProjectionOfVector(RealVector v)
    {
        ArgumentNullException.ThrowIfNull(v);

        if (SubspaceDimensions == 0)
            throw new InvalidOperationException("Cannot factor a vector out of a scalar subspace.");

        return FactorOutLocalVector(GetMetricCrossVector(v));
    }

    /// <summary>
    /// Inverse of the orthogonal projection of a vector onto this subspace: (P·v)⁻¹ = P·v / ‖P·v‖². The division is
    /// done as (x/‖x‖)/‖x‖ with x = Qᵀv, so ‖x‖² is never formed. The unit direction Q·x/‖x‖ is the basis and 1/‖x‖ is
    /// the weight, so a long input vector does not fall under the zero tolerance of Vector(). Throws if the projection
    /// is zero.
    /// </summary>
    /// <param name="vector">The vector whose projection is inverted.</param>
    public GrassmannSubspace InverseProjectionOfVector(RealVector vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        if (SubspaceDimensions == 0)
            throw new InvalidOperationException("Left contraction with a scalar subspace yields zero, which has no inverse.");

        var x = GetMetricCrossVector(vector);
        var xNorm = QuadraticSpacesUtils.SafeNorm(QuadraticSpacesUtils.ValuesOf(x));
        if (!(xNorm > 0.0) || !double.IsFinite(xNorm))
            throw new InvalidOperationException("The projection of the vector onto the subspace is null or zero. Its inverse is undefined.");

        // Unit direction as the basis, length 1/‖x‖ as the weight.
        return BaseGrassmannSpace.Vector(BasisMatrix * (x / xNorm), 1.0 / xNorm);
    }

    /// <summary>
    /// Decomposes a vector into components in this subspace A and in subspace2 B, v ≈ a + b with a ∈ A and b ∈ B. The
    /// pair (a, b) is the least-squares fit of v by the frame F = [QA QB], so a + b is the orthogonal projection of v
    /// onto A ⊕ B. The coefficients are computed from the thin SVD F = U·Σ·Vᵀ as V·Σ⁻¹·Uᵀ·v, which never forms the
    /// normal-equation matrix FᵀF and so does not square its condition number. The same SVD decides whether A and B
    /// intersect: then σ_min(F) ≈ 2·sin(θ_min/2) is at rounding level and the decomposition is not unique, so the method
    /// throws. If one subspace is zero-dimensional, the other component is the orthogonal projection onto the other one.
    /// </summary>
    /// <param name="vector">The vector v to decompose.</param>
    /// <param name="subspace2">The second subspace B; it must be in a space of the same dimension.</param>
    public (RealVector componentThis, RealVector componentOther) Decompose(RealVector vector, GrassmannSubspace subspace2)
    {
        ArgumentNullException.ThrowIfNull(vector);
        ArgumentNullException.ThrowIfNull(subspace2);

        var n = SpaceDimensions;
        if (vector.Count != n || subspace2.SpaceDimensions != n)
            throw new ArgumentException("Dimension mismatch.");

        var dimA = SubspaceDimensions;
        var dimB = subspace2.SubspaceDimensions;

        // With one subspace empty, the other component is an ordinary orthogonal projection.
        if (dimA == 0 && dimB == 0)
            return (new DenseVector(n), new DenseVector(n));

        if (dimB == 0)
            return (ProjectVector(vector), new DenseVector(n));

        if (dimA == 0)
            return (new DenseVector(n), subspace2.ProjectVector(vector));

        // More than n columns cannot be independent, so the subspaces must intersect.
        var m = dimA + dimB;
        if (m > n)
            throw new InvalidOperationException("Cannot decompose vector: Subspaces intersect (not a Direct Sum).");

        var frame = BasisMatrix.Append(subspace2.BasisMatrix);
        var svd = frame.Svd(computeVectors: true);
        var s = svd.S;

        if (s.Count < m || !(s[m - 1] > Tolerances.Rank * Math.Max(1.0, s[0])))
            throw new InvalidOperationException("Cannot decompose vector: Subspaces intersect (not a Direct Sum).");

        // y = Σ⁻¹·Uᵀ·v over the m leading left singular vectors, then x = V·y.
        var y = new DenseVector(m);
        for (var i = 0; i < m; i++)
            y[i] = svd.U.Column(i).DotProduct(vector) / s[i];

        var x = svd.VT.TransposeThisAndMultiply(y);

        var xA = x.SubVector(0, dimA);
        var xB = x.SubVector(dimA, dimB);
        return (BasisMatrix * xA, subspace2.BasisMatrix * xB);
    }

    /// <summary>
    /// Replaces the basis by a random basis of the same subspace, keeping the same blade up to sign.
    /// For grade 1 the sign is flipped at random. For higher grades, the basis is multiplied on the right by an
    /// orthogonal matrix Q₀ obtained from the QR decomposition of a Gaussian k×k matrix, with column signs fixed so
    /// that diag(R) is positive. The weight is adjusted by the sign of det Q₀, unless orientation is ignored.
    /// </summary>
    /// <param name="rng">The random number generator.</param>
    /// <param name="ignoreOrientation">When true, the weight is kept unchanged even if the orientation flips.</param>
    public GrassmannSubspace RandomizeBasis(Random rng, bool ignoreOrientation = false)
    {
        var k = SubspaceDimensions;
        if (k == 0) return this;
        if (k == 1)
        {
            // A grade-1 blade changes only by sign under a change of basis.
            var flip = rng.NextDouble() > 0.5 ? 1.0 : -1.0;
            return BaseGrassmannSpace.Subspace(BasisMatrix * flip, Weight * flip, assumeOrthonormal: true);
        }

        // Draw a Gaussian k×k matrix and orthogonalize it by QR to obtain a random orthogonal matrix q.
        var normalDist = new Normal(0.0, 1.0, rng);
        var randomMatrix = DenseMatrix.CreateRandom(k, k, normalDist);
        var qr = randomMatrix.QR();
        var q = (DenseMatrix)qr.Q;
        var r = qr.R;

        // Flip the columns of q where diag(R) is negative, so that the QR factorization is unique.
        for (var i = 0; i < k; i++)
        {
            if (r[i, i] < 0)
            {
                var col = q.Column(i);
                col.Multiply(-1.0, col);
                q.SetColumn(i, col);
            }
        }

        // The new basis spans the same subspace; the weight picks up the orientation sign of q.
        var newBasisMatrix = BasisMatrix * q;
        var newWeight = ignoreOrientation ? Weight : Weight * q.DeterminantSign(Tolerances.Zero);
        return BaseGrassmannSpace.Subspace(newBasisMatrix, newWeight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Keeps only the basis vectors for which the predicate returns true. The result is the blade spanned by the
    /// retained columns, with the same weight.
    /// </summary>
    /// <param name="filter">A predicate applied to each basis column.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GrassmannSubspace FilterBasisVectors(Func<RealVector, bool> filter)
    {
        var basisMatrix = Matrix<double>.Build.DenseOfColumnVectors(BasisMatrix.EnumerateColumns().Where(filter));
        return BaseGrassmannSpace.Subspace(basisMatrix, Weight, true);
    }

    /// <summary>
    /// Principal angles θ₁ ≤ θ₂ ≤ ⋯ between this subspace and subspace2, from the singular values of the cross-Gram
    /// matrix of the two orthonormal bases, computed through sines for accuracy at small angles. If either subspace is
    /// zero-dimensional, the result is a single angle of π/2.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    public IEnumerable<double> GetPrincipalAngles(GrassmannSubspace subspace2)
    {
        ArgumentNullException.ThrowIfNull(subspace2);

        if (SubspaceDimensions == 0 || subspace2.SubspaceDimensions == 0)
            return [Math.PI / 2.0];

        return BasisMatrix.EuclideanPrincipalAngles(subspace2.BasisMatrix);
    }

    /// <summary>
    /// Returns the smallest principal angle θ₁ between this subspace and subspace2, the angle of the closest
    /// pair of directions. Principal angles come from the singular values of the cross-Gram matrix, and the
    /// sine-based computation keeps very small angles accurate. Returns π/2 if either subspace has dimension zero.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    public double GetMinPrincipalAngle(GrassmannSubspace subspace2)
    {
        if (SubspaceDimensions == 0 || subspace2.SubspaceDimensions == 0) return Math.PI / 2.0;
        return BasisMatrix.EuclideanPrincipalAngles(subspace2.BasisMatrix)[0];
    }

    /// <summary>
    /// Returns the largest principal angle θₘ between this subspace and subspace2, the angle of the most
    /// distant pair of directions. Returns π/2 if either subspace has dimension zero.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    public double GetMaxPrincipalAngle(GrassmannSubspace subspace2)
    {
        if (SubspaceDimensions == 0 || subspace2.SubspaceDimensions == 0) return Math.PI / 2.0;
        return BasisMatrix.EuclideanPrincipalAngles(subspace2.BasisMatrix)[^1];
    }

    /// <summary>
    /// Gap distance between two subspaces of equal dimension: the sine of the largest principal angle. It is 0 when
    /// the subspaces coincide, and 1 when either is zero-dimensional or the dimensions differ.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    public double GetGapDistance(GrassmannSubspace subspace2)
    {
        ArgumentNullException.ThrowIfNull(subspace2);

        var k1 = SubspaceDimensions;
        var k2 = subspace2.SubspaceDimensions;

        if (k1 == 0 && k2 == 0) return 0.0;
        if (k1 == 0 || k2 == 0 || k1 != k2) return 1.0;
        if (ReferenceEquals(this, subspace2)) return 0.0;

        return BasisMatrix.LargestPrincipalSine(subspace2.BasisMatrix);
    }

    /// <summary>
    /// Geodesic distance on the Grassmannian, computed as the root-mean-square of the principal angles. Missing
    /// directions, when the dimensions differ, are padded with the angle π/2.
    /// </summary>
    /// <param name="subspace2">The other subspace.</param>
    public double GetGeodesicDistance(GrassmannSubspace subspace2)
    {
        ArgumentNullException.ThrowIfNull(subspace2);

        var k1 = SubspaceDimensions;
        var k2 = subspace2.SubspaceDimensions;

        if (k1 == 0 && k2 == 0) return 0.0;

        var angles = GetPrincipalAngles(subspace2).ToList();
        var maxDim = Math.Max(k1, k2);
        while (angles.Count < maxDim) angles.Add(Math.PI / 2.0);

        if (angles.Count == 0) return 0.0;

        // Root-mean-square of the angles; any non-finite angle is an error.
        var sumSq = 0.0;
        foreach (var theta in angles)
        {
            if (!double.IsFinite(theta))
                throw new InvalidOperationException("Principal-angle computation produced a non-finite value.");

            sumSq += theta * theta;
        }

        return Math.Sqrt(sumSq / angles.Count);
    }

    /// <summary>
    /// Chordal distance between two subspaces of equal dimension: √(Σ sin²θᵢ), computed from the principal angles.
    /// It is zero for identical subspaces and throws if the dimensions differ.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public double GetChordalDistance(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (SubspaceDimensions != other.SubspaceDimensions)
            throw new ArgumentException("Chordal distance requires subspaces of the exact same dimension.");

        if (ReferenceEquals(this, other) || SubspaceDimensions == 0) return 0.0;

        IReadOnlyList<double> angles = BasisMatrix.EuclideanPrincipalAngles(other.BasisMatrix);

        // Sum of squared sines; using sin θ directly keeps small angles accurate.
        var sumSq = 0.0;
        foreach (var theta in angles)
        {
            var s = Math.Sin(theta);
            sumSq += s * s;
        }

        return Math.Sqrt(sumSq);
    }

    /// <summary>
    /// Blade distance ‖A − B‖ between two subspaces of the same grade, with the weights included. Using
    /// ‖A − B‖² = (w₁ − w₂)² + 2·w₁·w₂·(1 − det C), where C is the cross-Gram matrix, and 1 − det C is computed
    /// as 1 − Π cos θᵢ. For small angles the recurrence d ← d·(1 − uᵢ) + uᵢ with uᵢ = 2 sin²(θᵢ/2) avoids
    /// cancellation. Different grades give the Grassmann norm of the weights. Zero weights give the Hypot distance.
    /// </summary>
    /// <param name="other">The other blade.</param>
    public double GetBladeDistance(GrassmannSubspace other)
    {
        ArgumentNullException.ThrowIfNull(other);

        var k = SubspaceDimensions;
        var w1 = Weight;
        var w2 = other.Weight;

        if (k != other.SubspaceDimensions) return double.Hypot(w1, w2);
        if (k == 0) return Math.Abs(w1 - w2);
        if (w1 == 0.0 || w2 == 0.0) return double.Hypot(w1, w2);

        var crossSign = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix).DeterminantSign(Tolerances.Zero);
        if (crossSign.IsZero) return double.Hypot(w1, w2);

        IReadOnlyList<double> angles = BasisMatrix.EuclideanPrincipalAngles(other.BasisMatrix);

        double oneMinusDet;
        if (crossSign.IsPositive)
        {
            // 1 − Π cos θᵢ by the recurrence d ← d·(1 − uᵢ) + uᵢ with uᵢ = 1 − cos θᵢ = 2 sin²(θᵢ/2):
            // every term is non-negative, so no cancellation at any angle scale.
            oneMinusDet = 0.0;
            foreach (var theta in angles)
            {
                var halfSine = Math.Sin(0.5 * theta);
                var u = 2.0 * halfSine * halfSine;
                oneMinusDet = oneMinusDet * (1.0 - u) + u;
            }
        }
        else
        {
            // Opposite orientation: det C is negative, so 1 − det C = 1 + Π cos θᵢ.
            var productCos = 1.0;
            foreach (var theta in angles)
                productCos *= Math.Cos(theta);
            oneMinusDet = 1.0 + productCos;
        }

        var diff = w1 - w2;
        var distanceSq = diff * diff + 2.0 * w1 * w2 * oneMinusDet;
        return Math.Sqrt(Math.Max(0.0, distanceSq));
    }

    /// <summary>
    /// The volume overlap |det(QAᵀQB)| between two subspaces of equal dimension, computed through the logarithm of
    /// the determinant. Returns 0 if the dimensions differ.
    /// </summary>
    /// <param name="other">The other subspace.</param>
    public double GetVolumeOverlap(GrassmannSubspace other)
    {
        if (SubspaceDimensions != other.SubspaceDimensions) return 0.0;
        var crossGram = BasisMatrix.TransposeThisAndMultiply(other.BasisMatrix);
        var logAbsDet = crossGram.GetSquareMatrixDeterminantData(Tolerances.Zero).LogOfAbs;
        return Math.Exp(logAbsDet);
    }

    /// <summary>
    /// The Fréchet variance of a list of subspaces around this one: the mean of the squared chordal distances.
    /// Returns 0 for an empty list.
    /// </summary>
    /// <param name="subspaces">The subspaces to measure against.</param>
    public double GetFrechetVariance(IReadOnlyList<GrassmannSubspace> subspaces)
    {
        if (subspaces.Count == 0) return 0.0;
        var varianceSum = 0.0;
        foreach (var sub in subspaces)
        {
            var dist = GetChordalDistance(sub);
            varianceSum += dist * dist;
        }
        return varianceSum / subspaces.Count;
    }

    /// <summary>
    /// Geodesic interpolation between this subspace and the target, with the parameter t ∈ [0, 1]. The subspace moves
    /// along the Grassmannian geodesic defined by the principal angles, and the weight is interpolated on a log scale
    /// (geometrically). The orientation is continuous: if A and B induce the same orientation along the geodesic the
    /// sign is constant, otherwise it switches at t = ½ (the blade has to pass through zero). Returns this subspace at
    /// t ≤ 0 and the target at t ≥ 1. Both subspaces must have the same dimension.
    /// </summary>
    /// <param name="target">The subspace at t = 1.</param>
    /// <param name="t">The interpolation parameter.</param>
    public GrassmannSubspace Slerp(GrassmannSubspace target, double t)
    {
        ArgumentNullException.ThrowIfNull(target);

        var k = SubspaceDimensions;
        var n = SpaceDimensions;

        if (k != target.SubspaceDimensions)
            throw new ArgumentException("Subspaces must have the exact same dimension to interpolate.");

        if (t <= Tolerances.Zero) return this;
        if (t >= 1.0 - Tolerances.Zero) return target;

        // Interpolate the magnitudes geometrically: exp((1 − t)·log|wA| + t·log|wB|).
        var magA = Math.Max(Tolerances.Zero, Math.Abs(Weight));
        var magB = Math.Max(Tolerances.Zero, Math.Abs(target.Weight));
        var interpolatedMagnitude = Math.Exp((1.0 - t) * Math.Log(magA) + t * Math.Log(magB));

        // Scalars: only the magnitude and sign change.
        if (k == 0)
        {
            var scalarSignA = Math.Sign(Weight);
            var scalarSignB = Math.Sign(target.Weight);
            var scalarSign = scalarSignA == scalarSignB ? scalarSignA : (t < 0.5 ? scalarSignA : scalarSignB);

            return BaseGrassmannSpace.Subspace(new DenseMatrix(n, 0), interpolatedMagnitude * scalarSign, assumeOrthonormal: true);
        }

        // SVD of QAᵀQB = U Σ Vᵀ gives the principal directions and angles. UA = QA·U and W = QB·V are aligned frames.
        var svd = BasisMatrix.TransposeThisAndMultiply(target.BasisMatrix).Svd(computeVectors: true);
        var u = svd.U;
        var s = svd.S;
        var v = svd.VT.Transpose();

        var ua = DenseMatrix.OfMatrix(BasisMatrix * u);
        var w = DenseMatrix.OfMatrix(target.BasisMatrix * v);    // becomes Q_B·V − Q_A·U·Σ below
        var uaValues = ua.Values;
        var wValues = w.Values;

        // Replace each column of W by its component orthogonal to the aligned frame: W ← QB·V − QA·U·Σ.
        for (var j = 0; j < k; j++)
        {
            var sj = s[j];
            var offset = j * n;
            for (var r = 0; r < n; r++)
                wValues[offset + r] -= sj * uaValues[offset + r];
        }

        // Each aligned pair (ua_j, w_j) is rotated by the angle t·θ_j, where θ_j = atan2(‖w_j‖, s_j) is its principal angle.
        var interpolatedBasis = new DenseMatrix(n, k);
        var basisValues = interpolatedBasis.Values;

        for (var j = 0; j < k; j++)
        {
            var offset = j * n;

            var wNormSq = 0.0;
            for (var r = 0; r < n; r++) wNormSq += wValues[offset + r] * wValues[offset + r];
            var sinTheta = Math.Sqrt(wNormSq);

            // Zero angle: the pair is already aligned, so keep the first vector.
            if (!(sinTheta > 0.0))
            {
                Array.Copy(uaValues, offset, basisValues, offset, n);
                continue;
            }

            var theta = Math.Atan2(sinTheta, s[j]);
            var cosT = Math.Cos(t * theta);
            var sinT = Math.Sin(t * theta) / sinTheta;

            for (var r = 0; r < n; r++)
                basisValues[offset + r] = cosT * uaValues[offset + r] + sinT * wValues[offset + r];
        }

        // Q_A·U represents det(U)·[A]; Q_B·V represents det(V)·[B]
        var signA = Math.Sign(Weight) * (u.Determinant() < 0.0 ? -1 : 1);
        var signB = Math.Sign(target.Weight) * (v.Determinant() < 0.0 ? -1 : 1);
        var interpolatedSign = signA == signB ? signA : (t < 0.5 ? signA : signB);

        return BaseGrassmannSpace.Subspace(interpolatedBasis, interpolatedMagnitude * interpolatedSign, assumeOrthonormal: true);
    }

    /// <summary>
    /// Karcher (Fréchet) mean of a list of subspaces of equal dimension, computed by Riemannian gradient descent on the
    /// Grassmannian Gr(k, n). Each iteration computes the logarithm Log_Q(P) = U·atan(Σ)·Vᵀ for every subspace, where
    /// U·Σ·Vᵀ is the thin SVD of P(QᵀP)⁻¹ − Q, averages these tangent vectors, and moves the mean along the averaged
    /// direction with the exponential map Exp_Q(Δ) = (Q·V·cos Σ + U·sin Σ)·Vᵀ, followed by re-orthonormalization. The
    /// weight is the mean magnitude, with the sign chosen by majority vote of the orientations relative to the mean basis.
    /// </summary>
    /// <param name="subspaces">The subspaces to average; all must have the same dimension.</param>
    /// <param name="maxIterations">The maximum number of gradient steps.</param>
    public GrassmannSubspace GetKarcherMean(IReadOnlyList<GrassmannSubspace> subspaces, int maxIterations = 30)
    {
        if (subspaces == null || subspaces.Count == 0)
            throw new ArgumentException("Subspace list cannot be empty.");

        var k = subspaces[0].SubspaceDimensions;
        var n = subspaces[0].BaseGrassmannSpace.Dimensions;

        if (subspaces.Any(sub => sub.SubspaceDimensions != k))
            throw new ArgumentException("All subspaces must have the same dimension to compute a mean.");

        if (subspaces.Count == 1 || k == 0) return subspaces[0];

        // Start the iteration from the first subspace's basis.
        RealMatrix meanBasis = subspaces[0].BasisMatrix.Clone();
        var tolerances = subspaces[0].Tolerances;

        var deltaSum = new DenseMatrix(n, k);

        for (var iteration = 0; iteration < maxIterations; iteration++)
        {
            deltaSum.Clear();

            // Accumulate the logarithm of each subspace at the current mean.
            foreach (var sub in subspaces)
            {
                var p = sub.BasisMatrix;
                var qtpInverse = RobustInvert(meanBasis.TransposeThisAndMultiply(p), tolerances);
                var x = p * qtpInverse - meanBasis;

                var (u, s, vt) = x.ThinSvd();

                var atanS = new double[k];
                for (var i = 0; i < k; i++) atanS[i] = Math.Atan(s[i]);

                deltaSum.Add(ScaleColumns(u, atanS) * vt, deltaSum);
            }

            // The averaged tangent vector is the mean of the logarithms.
            deltaSum.Multiply(1.0 / subspaces.Count, deltaSum);

            if (deltaSum.FrobeniusNorm() < tolerances.Convergence)
                break;

            // Take a step along the geodesic using the exponential map, then re-orthonormalize by QR.
            var (eU, eS, eVt) = deltaSum.ThinSvd();

            var cosS = new double[k];
            var sinS = new double[k];
            for (var i = 0; i < k; i++)
            {
                cosS[i] = Math.Cos(eS[i]);
                sinS[i] = Math.Sin(eS[i]);
            }

            var next = (ScaleColumns(meanBasis * eVt.Transpose(), cosS) + ScaleColumns(eU, sinS)) * eVt;

            // Re-orthonormalize; the QR factor's sign convention is fixed so that diag(R) is positive.
            var qr = next.QR(QRMethod.Thin);
            var q = DenseMatrix.OfMatrix(qr.Q);
            var qValues = q.Values;

            for (var c = 0; c < k; c++)
            {
                if (qr.R[c, c] >= 0) continue;
                for (var r = 0; r < n; r++) qValues[c * n + r] = -qValues[c * n + r];
            }

            meanBasis = q;
        }

        // Weight: mean magnitude, with the sign given by the majority of sign(wᵢ)·sign det(Q_meanᵀQᵢ).
        var magnitudeSum = 0.0;
        var orientationVote = 0;
        foreach (var sub in subspaces)
        {
            magnitudeSum += Math.Abs(sub.Weight);

            var relative = meanBasis.TransposeThisAndMultiply(sub.BasisMatrix).DeterminantSign(tolerances.Zero);
            var basisSign = relative.IsPositive ? 1 : relative.IsNegative ? -1 : 0;
            orientationVote += Math.Sign(sub.Weight) * basisSign;
        }

        var finalWeight = magnitudeSum / subspaces.Count * (orientationVote < 0 ? -1.0 : 1.0);

        return BaseGrassmannSpace.Subspace(meanBasis, finalWeight, assumeOrthonormal: true);
    }

    /// <summary>
    /// Least-squares solution of A·x ≈ b, with x restricted to this subspace: x = Q·z, where z minimizes ‖(A·Q)z − b‖.
    /// The computation is Grassmann and does not use the metric. Returns the zero vector for a scalar subspace.
    /// </summary>
    /// <param name="a">The matrix A with n columns.</param>
    /// <param name="b">The right-hand side vector b.</param>
    public RealVector SolveConstrainedLeastSquares(RealMatrix a, RealVector b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.ColumnCount != SpaceDimensions)
            throw new ArgumentException("Matrix column count must match the space dimension.", nameof(a));

        if (SubspaceDimensions == 0)
            return new DenseVector(SpaceDimensions);

        var reducedA = a * BasisMatrix;
        var z = reducedA.Solve(b);
        return BasisMatrix * z;
    }

    /// <summary>
    /// Total least-squares solution of A·x ≈ b with x in this subspace. The augmented matrix [A·Q, b] is decomposed
    /// by SVD, and the last right singular vector v = (vz, v_last) gives the solution x = Q·(−vz / v_last). The method
    /// throws if the last component v_last is essentially zero, since the solution is then undefined.
    /// </summary>
    /// <param name="a">The matrix A with n columns.</param>
    /// <param name="b">The right-hand side vector b.</param>
    public RealVector SolveConstrainedTotalLeastSquares(RealMatrix a, RealVector b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        if (a.ColumnCount != SpaceDimensions)
            throw new ArgumentException("Matrix column count must match the space dimension.", nameof(a));

        if (SubspaceDimensions == 0)
            return new DenseVector(SpaceDimensions);

        var reducedA = a * BasisMatrix;
        var augmented = DenseMatrix.Build.DenseOfColumnVectors(reducedA.EnumerateColumns().Concat([b]));

        // The right singular vector of the smallest singular value spans the null direction of [A·Q, b].
        var svd = augmented.Svd();
        var v = svd.VT.Transpose();
        var lastCol = v.Column(v.ColumnCount - 1);

        var vz = lastCol.SubVector(0, SubspaceDimensions);
        var vLast = lastCol[lastCol.Count - 1];

        if (Math.Abs(vLast) < Tolerances.Zero)
            throw new InvalidOperationException("Total least squares solution is degenerate: v_last ≈ 0.");

        return BasisMatrix * (-vz / vLast);
    }

    /// <summary>
    /// Aligns the first k basis columns with the standard basis vectors e₁,…,e_k by a sequence of Householder
    /// reflections.  Returns the aligned subspace and the similitude that represents the
    /// applied map. The normals are stored in reverse application order to match the similitude convention, in which
    /// the matrix is R(n₀)·R(n₁)⋯ (the last normal acts first, since reflections do not commute).
    /// </summary>
    /// <param name="k">The number of leading columns to align.</param>
    public (GrassmannSubspace alignedSubspace, GrassmannSimilitude similitude) AlignWithBasis(int k)
    {
        var basis = DenseMatrix.OfMatrix(BasisMatrix);
        var basisValues = basis.Values;
        var n = basis.RowCount;
        var subspaceDim = basis.ColumnCount;
        var alignCount = Math.Min(k, subspaceDim);

        var normals = new List<RealVector>(alignCount);
        var x = new DenseVector(n);
        var v = new DenseVector(n);
        var overlaps = new double[subspaceDim];

        for (var j = 0; j < alignCount; j++)
        {
            // Take column j and zero its first j entries, so that it is orthogonal to the earlier aligned directions.
            Array.Copy(basisValues, j * n, x.Values, 0, n);
            for (var i = 0; i < j; i++) x[i] = 0.0;

            var xNormSq = x.DotProduct(x);
            if (Math.Abs(xNormSq) < Tolerances.Zero) continue;

            // Householder vector v = x − α·e_j, with α = −sign(x_j)·‖x‖ chosen to avoid cancellation.
            var alpha = Math.Sqrt(xNormSq);
            if (x[j] >= 0) alpha = -alpha;

            x.CopyTo(v);
            v[j] -= alpha;

            var vNormSq = v.DotProduct(v);
            if (Math.Abs(vNormSq) < Tolerances.Zero) continue;

            // Apply the reflection I − 2vvᵀ/‖v‖² to every basis column.
            for (var c = 0; c < subspaceDim; c++)
            {
                var sum = 0.0;
                var offset = c * n;
                for (var r = 0; r < n; r++) sum += v[r] * basisValues[offset + r];
                overlaps[c] = sum;
            }

            var tau = -2.0 / vNormSq;
            for (var c = 0; c < subspaceDim; c++)
            {
                var factor = tau * overlaps[c];
                var offset = c * n;
                for (var r = 0; r < n; r++) basisValues[offset + r] += factor * v[r];
            }

            normals.Add(v / Math.Sqrt(vNormSq));
        }

        normals.Reverse();

        var alignedSubspace = BaseGrassmannSpace.Subspace(basis, Weight, false);
        var similitudeMatrix = normals.Count > 0
            ? DenseMatrix.Build.DenseOfColumnVectors(normals)
            : new DenseMatrix(n, 0);

        return (alignedSubspace, BaseGrassmannSpace.Similitude(similitudeMatrix));
    }

    /// <summary>
    /// Aligns each basis column with the corresponding target column by a sequence of Grassmann reflections. Column j,
    /// made orthogonal to the already aligned target directions, is mapped exactly onto the direction of target
    /// column j. Returns the reflected subspace and the similitude of the applied map, with normals stored in reverse
    /// application order. 
    /// </summary>
    /// <param name="targetSubspace">The subspace whose columns are the alignment targets.</param>
    public (GrassmannSubspace alignedSubspace, GrassmannSimilitude similitude) AlignWithSubspace(GrassmannSubspace targetSubspace)
    {
        ArgumentNullException.ThrowIfNull(targetSubspace);

        var basis = DenseMatrix.OfMatrix(BasisMatrix);
        var basisValues = basis.Values;
        var n = basis.RowCount;
        var k = basis.ColumnCount;

        var targetValues = targetSubspace.BasisValues;
        var alignCount = Math.Min(k, targetSubspace.SubspaceDimensions);
        var reflections = new List<RealVector>(2 * alignCount);

        var alignTolerance = 8.0 * Float64Utils.MachineEpsilon * Math.Max(1, n);
        var zeroSq = Tolerances.Zero * Tolerances.Zero;

        var x = new double[n];
        var y = new double[n];
        var diff = new double[n];
        var sum = new double[n];

        for (var j = 0; j < alignCount; j++)
        {
            Array.Copy(basisValues, j * n, x, 0, n);
            Array.Copy(targetValues, j * n, y, 0, n);

            // remove the components along the already aligned target directions
            for (var i = 0; i < j; i++)
            {
                var target = targetValues.AsSpan(i * n, n);
                var targetNormSq = QuadraticSpacesUtils.Dot(target, target);
                if (targetNormSq <= zeroSq) continue;

                var factorX = QuadraticSpacesUtils.Dot(x, target) / targetNormSq;
                var factorY = QuadraticSpacesUtils.Dot(y, target) / targetNormSq;
                for (var r = 0; r < n; r++)
                {
                    x[r] -= factorX * target[r];
                    y[r] -= factorY * target[r];
                }
            }

            var xNormSq = QuadraticSpacesUtils.Dot(x, x);
            var yNormSq = QuadraticSpacesUtils.Dot(y, y);
            if (xNormSq <= zeroSq || yNormSq <= zeroSq) continue;

            // Scale y so that x and αy have equal norms; a reflection then maps x onto αy.
            var alpha = Math.Sqrt(xNormSq / yNormSq);

            var diffNormSq = 0.0;
            var sumNormSq = 0.0;
            for (var r = 0; r < n; r++)
            {
                var scaledY = alpha * y[r];
                diff[r] = x[r] - scaledY;
                sum[r] = x[r] + scaledY;
                diffNormSq += diff[r] * diff[r];
                sumNormSq += sum[r] * sum[r];
            }

            // Already aligned to the tolerance: no reflection needed.
            if (Math.Sqrt(diffNormSq) <= alignTolerance * Math.Sqrt(xNormSq))
                continue;

            // Use the reflection with the better-conditioned normal: x → αy, or x → −αy followed by −αy → αy.
            if (diffNormSq >= sumNormSq)
            {
                Reflect(diff, diffNormSq);          // x → αy
            }
            else
            {
                Reflect(sum, sumNormSq);            // x → −αy
                Reflect(y, yNormSq);                // −αy → αy
            }
        }

        reflections.Reverse();

        var alignedSubspace = BaseGrassmannSpace.Subspace(basis, Weight, false);
        var similitudeMatrix = reflections.Count > 0
            ? DenseMatrix.Build.DenseOfColumnVectors(reflections)
            : new DenseMatrix(n, 0);

        return (alignedSubspace, BaseGrassmannSpace.Similitude(similitudeMatrix));

        // Applies the Householder reflection with the given normal to every basis column, and records the unit normal.
        void Reflect(double[] normal, double normalSq)
        {
            var tau = -2.0 / normalSq;

            for (var c = 0; c < k; c++)
            {
                var column = basisValues.AsSpan(c * n, n);
                var dot = QuadraticSpacesUtils.Dot(normal, column);
                if (dot == 0.0) continue;

                var factor = tau * dot;
                for (var r = 0; r < n; r++)
                    column[r] += factor * normal[r];
            }

            var inverseNorm = 1.0 / Math.Sqrt(normalSq);
            var unit = new DenseVector(n);
            for (var r = 0; r < n; r++)
                unit[r] = normal[r] * inverseNorm;

            reflections.Add(unit);
        }
    }

    /// <summary>
    /// Rotates this subspace's basis so that it is aligned with the target subspace, using the optimal
    /// orthogonal rotation R that maps the reflected basis onto the target basis. The new basis is R·B and the
    /// weight of the reflected subspace is kept.
    /// </summary>
    /// <param name="reflectedSubspaceBase">The subspace whose basis is rotated.</param>
    /// <param name="target">The subspace to align with.</param>
    public GrassmannSubspace AlignTo(GrassmannSubspace reflectedSubspaceBase, GrassmannSubspace target)
    {
        // Compute the optimal orthogonal rotation between the two bases, then apply it to the reflected basis.
        var rotation = reflectedSubspaceBase.BasisMatrix.GetOptimalEuclideanSubspaceRotationMatrix(target.BasisMatrix);
        var newBasis = rotation * reflectedSubspaceBase.BasisMatrix;
        return new GrassmannSubspace(BaseGrassmannSpace, newBasis, reflectedSubspaceBase.Weight, true);
    }

    /// <summary>
    /// Returns the orthogonal matrix R that best rotates this subspace onto subspace2, judged at the level of
    /// the subspaces themselves (independent of the choice of basis).
    /// </summary>
    /// <param name="subspace2">The subspace to rotate towards.</param>
    /// <param name="weights">Optional per-direction weights; null means uniform weighting.</param>
    public RealMatrix GetOptimalSubspaceRotationMatrix(GrassmannSubspace subspace2, double[] weights = null!)
    {
        return BasisMatrix.GetOptimalEuclideanSubspaceRotationMatrix(subspace2.BasisMatrix, weights);
    }

    /// <summary>
    /// Returns the orthogonal matrix R that best rotates this subspace's basis frame onto the basis frame of
    /// subspace2. Unlike GetOptimalSubspaceRotationMatrix, this is sensitive to the individual basis vectors.
    /// </summary>
    /// <param name="subspace2">The subspace whose basis frame is the target.</param>
    /// <param name="weights">Optional per-vector weights; null means uniform weighting.</param>
    public RealMatrix GetOptimalBasisRotationMatrix(GrassmannSubspace subspace2, double[] weights = null!)
    {
        return BasisMatrix.GetOptimalEuclideanFrameRotationMatrix(subspace2.BasisMatrix, weights);
    }

    /// <summary>Returns the geometric-algebra text form of the subspace, using the default basis labels.</summary>
    public override string ToString() => ToGaText();

    /// <summary>
    /// Formats the blade as plain text in the form c·&lt;e₁,e₂,…&gt;, with the terms in ascending order of grade
    /// and then by index set. Each basis element is labelled by the given subscripts; if none are given, the labels
    /// are 1, 2, …, n. Returns "0" when no coefficient survives the tolerance. Labels are checked against the dimension.
    /// </summary>
    /// <param name="basisSubscripts">Optional labels for the n basis vectors.</param>
    public string ToGaText(string[]? basisSubscripts = null)
    {
        var bs = basisSubscripts is null
            ? SpaceDimensions.GetRange(i => (i + 1).ToString()).ToArray()
            : basisSubscripts.Length == SpaceDimensions ? basisSubscripts : throw new InvalidOperationException();

        var newDict = GetGaBasisScalarDictionary();
        if (newDict.Count == 0) return "0";

        // Drop negligible terms and sort by grade, then by index set.
        var sortedTerms = newDict
            .Where(kv => Math.Abs(kv.Value) > Tolerances.Zero)
            .OrderBy(kv => kv.Key.Count)
            .ThenBy(kv => kv.Key)
            .ToList();

        if (sortedTerms.Count == 0) return "0";

        var sb = new StringBuilder();
        for (var t = 0; t < sortedTerms.Count; t++)
        {
            var (set, c) = sortedTerms[t];
            sb.Append(FormatTerm(set, c, isFirst: t == 0));
        }

        return sb.Length == 0 ? "0" : sb.ToString();

        // Formats a real number: NaN and infinity get placeholders, near-integers print without decimals,
        // and anything else uses six significant digits.
        string FormatNumber(double value)
        {
            if (double.IsNaN(value))  return @"\text{NaN}";
            if (double.IsInfinity(value)) return @"\infty";
            return value.IsNearInteger(Tolerances.Equivalence)
                ? value.Round().ToString(CultureInfo.InvariantCulture)
                : value.ToString("G6");
        }

        // Formats one term: sign, optional coefficient (omitted when it is ±1), and the blade label <…>.
        string FormatTerm(IndexSet set, double coeff, bool isFirst)
        {
            var absCoeff = Math.Abs(coeff);
            var grade = set.Count;

            string prefix;
            if (isFirst) prefix = coeff < 0 ? "-" : "";
            else prefix = coeff < 0 ? " - " : " + ";

            if (grade == 0) return prefix + FormatNumber(absCoeff);

            var coeffStr = absCoeff.IsNearOne(Tolerances.Equivalence) ? "" : FormatNumber(absCoeff) + " ";

            var blade = new StringBuilder();
            blade.Append("<");
            for (var i = 0; i < set.Count; i++)
            {
                if (i > 0) blade.Append(",");
                blade.Append(bs[set[i]]);
            }
            blade.Append(">");

            return prefix + coeffStr + blade;
        }
    }

    /// <summary>
    /// Formats the blade as LaTeX, with each term written as a coefficient times e with a subscript. Coefficients
    /// near simple fractions with denominator at most 20 are written as the fraction num/den. Otherwise the same ordering
    /// and labelling rules as ToGaText apply.
    /// </summary>
    /// <param name="basisSubscripts">Optional labels for the n basis vectors.</param>
    public string ToGaLaTeX(string[]? basisSubscripts = null)
    {
        var bs = basisSubscripts is null
            ? SpaceDimensions.GetRange(i => (i + 1).ToString()).ToArray()
            : basisSubscripts.Length == SpaceDimensions ? basisSubscripts : throw new InvalidOperationException();

        var newDict = GetGaBasisScalarDictionary();
        if (newDict.Count == 0) return "0";

        // Drop negligible terms and sort by grade, then by index set.
        var sortedTerms = newDict
            .Where(kv => Math.Abs(kv.Value) > Tolerances.Zero)
            .OrderBy(kv => kv.Key.Count)
            .ThenBy(kv => kv.Key)
            .ToList();

        if (sortedTerms.Count == 0) return "0";

        var sb = new StringBuilder();
        for (var t = 0; t < sortedTerms.Count; t++)
        {
            var (set, c) = sortedTerms[t];
            sb.Append(FormatTerm(set, c, isFirst: t == 0));
        }

        return sb.Length == 0 ? "0" : sb.ToString();

        // Formats a real number as LaTeX: NaN and infinity get placeholders, integers print directly, and
        // values near a simple fraction with denominator at most 20 print as the fraction num/den.
        string FormatNumber(double value)
        {
            if (double.IsNaN(value))  return @"\text{NaN}";
            if (double.IsInfinity(value)) return @"\infty";

            if (value.IsNearInteger(Tolerances.Equivalence))
                return Math.Round(value).ToString(CultureInfo.InvariantCulture);

            // Check the common fractions first, then search denominators 2…20 for a close rational.
            if (value.IsNearEqual(1d / 2d, Tolerances.Equivalence)) return @"\frac{1}{2}";
            if (value.IsNearEqual(1d / 4d, Tolerances.Equivalence)) return @"\frac{1}{4}";
            if (value.IsNearEqual(3d / 4d, Tolerances.Equivalence)) return @"\frac{3}{4}";
            if (value.IsNearEqual(1d / 3d, Tolerances.Equivalence)) return @"\frac{1}{3}";
            if (value.IsNearEqual(2d / 3d, Tolerances.Equivalence)) return @"\frac{2}{3}";
            if (value.IsNearEqual(1d / 6d, Tolerances.Equivalence)) return @"\frac{1}{6}";
            if (value.IsNearEqual(5d / 6d, Tolerances.Equivalence)) return @"\frac{5}{6}";

            for (var den = 2; den <= 20; den++)
            {
                var num = Math.Round(value * den);
                if (value.IsNearEqual(num / den, Tolerances.Equivalence) && !num.IsNearZero(Tolerances.Zero))
                {
                    return num.IsNearOne(Tolerances.Equivalence)
                        ? $"\\frac{{1}}{{{den}}}"
                        : $"\\frac{{{num}}}{{{den}}}";
                }
            }

            return value.ToString("G6");
        }

        // Formats one term: sign, optional coefficient (omitted when it is ±1), and the blade written as e with a subscript.
        string FormatTerm(IndexSet set, double coeff, bool isFirst)
        {
            var absCoeff = Math.Abs(coeff);
            var grade = set.Count;

            string prefix;
            if (isFirst) prefix = coeff < 0 ? "-" : "";
            else prefix = coeff < 0 ? " - " : " + ";

            if (grade == 0) return prefix + FormatNumber(absCoeff);

            var coeffStr = absCoeff.IsNearOne(Tolerances.Equivalence) ? "" : FormatNumber(absCoeff) + " ";

            var blade = new StringBuilder();
            blade.Append(@"\boldsymbol{e}_{");
            for (var i = 0; i < set.Count; i++)
            {
                if (i > 0) blade.Append(",");
                blade.Append(bs[set[i]]);
            }
            blade.Append("}");

            return prefix + coeffStr + blade;
        }
    }

    /// <summary>
    /// Expands the blade into its coordinates on the standard basis of k-blades. The coefficient of the basis
    /// element e_{i₁}∧⋯∧e_{i_k} (for i₁ &lt; ⋯ &lt; i_k) is w·s·det(Q[{i₁…i_k}, :]), the k × k minor of Q. Terms
    /// whose magnitude is below the relative tolerance (Zero times the blade's scale) are dropped. Grades 1 to 3
    /// use closed formulas, and higher grades enumerate all index combinations and evaluate each minor.
    /// </summary>
    /// <param name="scalingFactor">An extra real factor s applied to every coefficient.</param>
    public Dictionary<IndexSet, double> GetGaBasisScalarDictionary(double scalingFactor = 1)
    {
        var dict = new Dictionary<IndexSet, double>();
        var n = SpaceDimensions;
        var k = SubspaceDimensions;

        // The coordinates are w·s·det(Q[S, :]) with |det(Q[S, :])| ≤ 1 for the orthonormal basis,
        // so the drop threshold is relative to the blade's own scale |w·s|. The old absolute
        // Tolerances.Zero floor silently deleted significant coordinates of small-|w| blades
        // (at |w| ≈ 1e-10 every coordinate of grade ≥ 2 went below it), so a rebuilt
        // Subspace(dictionary) lost the blade.
        var weightScale = Math.Abs(Weight * scalingFactor);
        var tol = Tolerances.Zero * weightScale;

        // Scalar: the only coefficient is the weight itself.
        if (k == 0)
        {
            if (weightScale > tol)
                dict[IndexSet.EmptySet] = Weight * scalingFactor;
            return dict;
        }

        if (weightScale <= tol) return dict;

        var denseBasis = BasisMatrix as DenseMatrix;
        var values = denseBasis?.Values;

        // Grade 1: the coefficient of e_i is the i-th component of the weighted vector.
        if (k == 1)
        {
            for (var i = 0; i < n; i++)
            {
                var coeff = Weight * scalingFactor * (values != null ? values[i] : BasisMatrix[i, 0]);
                if (Math.Abs(coeff) > tol)
                    dict[IndexSet.Unit(i)] = coeff;
            }
            return dict;
        }

        // Grade 2: the coefficient of e_i∧e_j is the 2×2 minor, q_i0·q_j1 − q_i1·q_j0.
        if (k == 2)
        {
            for (var i = 0; i < n; i++)
            {
                var q_i0 = values != null ? values[i] : BasisMatrix[i, 0];
                var q_i1 = values != null ? values[i + n] : BasisMatrix[i, 1];

                for (var j = i + 1; j < n; j++)
                {
                    var q_j0 = values != null ? values[j] : BasisMatrix[j, 0];
                    var q_j1 = values != null ? values[j + n] : BasisMatrix[j, 1];

                    var coeff = Weight * scalingFactor * (q_i0 * q_j1 - q_i1 * q_j0);
                    if (Math.Abs(coeff) > tol)
                        dict[IndexSet.Pair(i, j)] = coeff;
                }
            }
            return dict;
        }

        // Grade 3: the coefficient of e_i∧e_j∧e_l is the 3×3 minor, expanded along its first row.
        if (k == 3)
        {
            for (var i = 0; i < n; i++)
            {
                var q_i0 = values != null ? values[i] : BasisMatrix[i, 0];
                var q_i1 = values != null ? values[i + n] : BasisMatrix[i, 1];
                var q_i2 = values != null ? values[i + 2 * n] : BasisMatrix[i, 2];

                for (var j = i + 1; j < n; j++)
                {
                    var q_j0 = values != null ? values[j] : BasisMatrix[j, 0];
                    var q_j1 = values != null ? values[j + n] : BasisMatrix[j, 1];
                    var q_j2 = values != null ? values[j + 2 * n] : BasisMatrix[j, 2];

                    for (var l = j + 1; l < n; l++)
                    {
                        var q_l0 = values != null ? values[l] : BasisMatrix[l, 0];
                        var q_l1 = values != null ? values[l + n] : BasisMatrix[l, 1];
                        var q_l2 = values != null ? values[l + 2 * n] : BasisMatrix[l, 2];

                        var det =
                            q_i0 * (q_j1 * q_l2 - q_j2 * q_l1) -
                            q_i1 * (q_j0 * q_l2 - q_j2 * q_l0) +
                            q_i2 * (q_j0 * q_l1 - q_j1 * q_l0);

                        var coeff = Weight * scalingFactor * det;
                        if (Math.Abs(coeff) > tol)
                            dict[IndexSet.Triplet(i, j, l)] = coeff;
                    }
                }
            }
            return dict;
        }

        // Grade k ≥ 4: enumerate every k-element index set in lexicographic order and evaluate its minor.
        var comb = new int[k];
        for (var i = 0; i < k; i++) comb[i] = i;

        var kSq = k * k;
        var buffer = ArrayPool<double>.Shared.Rent(kSq);

        try
        {
            while (true)
            {
                // Copy the rows indexed by the current combination into a k × k buffer.
                for (var col = 0; col < k; col++)
                {
                    var srcOff = col * n;
                    var dstOff = col * k;

                    if (values != null)
                    {
                        for (var row = 0; row < k; row++)
                            buffer[dstOff + row] = values[srcOff + comb[row]];
                    }
                    else
                    {
                        for (var row = 0; row < k; row++)
                            buffer[dstOff + row] = BasisMatrix[comb[row], col];
                    }
                }

                // Pivot tolerance for the k ≥ 4 determinant stays absolute: the buffer holds a
                // k×k submatrix of the orthonormal basis (entries of magnitude ≤ 1), which does
                // not scale with the weight; only the coefficient drop rule above is relative.
                var det = ComputeDeterminant(buffer, k, Tolerances.Zero);
                var coeff = Weight * scalingFactor * det;

                if (Math.Abs(coeff) > tol)
                {
                    IndexSet key;

                    // For n ≤ 64 the index set fits in a 64-bit mask; otherwise store the indices as an array.
                    if (n <= 64)
                    {
                        ulong bits = 0;
                        for (var i = 0; i < k; i++) bits |= 1UL << comb[i];
                        key = IndexSet.CreateFromUInt64Pattern(bits);
                    }
                    else
                    {
                        var idxArr = new int[k];
                        comb.CopyTo(idxArr, 0);
                        key = IndexSet.Create(idxArr);
                    }

                    dict[key] = coeff;
                }

                // Advance to the next combination in lexicographic order; stop when none is left.
                var pos = k - 1;
                while (pos >= 0 && comb[pos] == n - k + pos) pos--;

                if (pos < 0) break;

                comb[pos]++;
                for (var i = pos + 1; i < k; i++) comb[i] = comb[i - 1] + 1;
            }
        }
        finally
        {
            ArrayPool<double>.Shared.Return(buffer);
        }

        return dict;

        // Determinant of a dim × dim column-major matrix by Gaussian elimination with partial pivoting. The
        // result is returned as sign · exp(log|det|), so overflow becomes ±∞ and underflow becomes 0.
        // A pivot with magnitude below the tolerance means the determinant is zero.
        static double ComputeDeterminant(double[] m, int dim, double tolerance)
        {
            if (dim == 1) return m[0];
            if (dim == 2) return m[0] * m[3] - m[2] * m[1];

            var logDet = 0.0;
            var sign = 1.0;

            for (var col = 0; col < dim; col++)
            {
                var pivotRow = col;
                var maxAbs = Math.Abs(m[col + col * dim]);

                for (var row = col + 1; row < dim; row++)
                {
                    var v = Math.Abs(m[row + col * dim]);
                    if (v > maxAbs) { maxAbs = v; pivotRow = row; }
                }

                if (maxAbs < tolerance) return 0.0;

                if (pivotRow != col)
                {
                    for (var c = col; c < dim; c++)
                    {
                        var i1 = col + c * dim; var i2 = pivotRow + c * dim;
                        (m[i1], m[i2]) = (m[i2], m[i1]);
                    }
                    sign = -sign;
                }

                var pivot = m[col + col * dim];
                logDet += Math.Log(Math.Abs(pivot));
                if (pivot < 0) sign = -sign;

                for (var row = col + 1; row < dim; row++)
                {
                    var factor = m[row + col * dim] / pivot;
                    for (var c = col + 1; c < dim; c++)
                        m[row + c * dim] -= factor * m[col + c * dim];
                }
            }

            if (logDet > 709.78) return double.PositiveInfinity * sign;
            if (logDet < -708.39) return 0.0;
            return sign * Math.Exp(logDet);
        }
    }
}
