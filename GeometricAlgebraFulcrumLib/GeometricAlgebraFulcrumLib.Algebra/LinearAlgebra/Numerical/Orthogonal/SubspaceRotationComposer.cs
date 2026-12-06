using System.Diagnostics;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;

/// <summary>
/// Composes rotations that map a k-dimensional source subspace U = span(u) onto a target
/// subspace V = span(v) of the n-dimensional Euclidean space. Every such rotation consists of
/// a fixed "base" part — the unique minimum-RMS (geodesic) rotation taking each principal
/// vector of U onto its partner in V, which is the identity on the orthogonal complement of
/// span(U) ∪ span(V) — followed by an arbitrary rotation acting only inside the common
/// orthogonal complement (the "null space" of the constraint).
/// <para>Random samples are produced by drawing a Haar-distributed rotation in that null
/// space (QR of a Gaussian matrix with a det = +1 sign fix) and embedding it as
/// I + N·(Q − I)·Nᵀ, where the columns of N span the null space.</para>
/// </summary>
public sealed class SubspaceRotationComposer
{
    /// <summary>The minimum-RMS base rotation mapping span(u) onto span(v).</summary>
    private readonly Matrix<double> _baseRotation;

    /// <summary>Orthonormal basis N (n×d) of the null space (orthogonal complement of span(u) ∪ span(v)), or null when d = 0.</summary>
    private readonly Matrix<double>? _nullBasis;

    /// <summary>Dimension d of the null space: d = n − rank([U V]).</summary>
    private readonly int _nullDim;

    /// <summary>Standard normal distribution N(0, 1) used to draw random rotations.</summary>
    private readonly IContinuousDistribution _normalDist;

    /// <summary>The dimension n of the ambient Euclidean space.</summary>
    public int VSpaceDimensions { get; }

    /// <summary>
    /// Indicates whether random sampling is possible. At least 2 null dimensions are required
    /// for SO(n) freedom: SO(1) is trivial (the only rotation of a line is the identity), so
    /// a nontrivial random rotation exists only for d ≥ 2.
    /// </summary>
    public bool CanSample => _nullDim >= 2;

    /// <summary>
    /// Constructs a subspace rotation composer from two frames spanning the source and target
    /// subspaces. The constructor precomputes the base (minimum-RMS) rotation and the null-space
    /// basis used for random sampling.
    /// </summary>
    /// <param name="u">n×k matrix whose columns span the source subspace U.</param>
    /// <param name="v">n×k matrix whose columns span the target subspace V.</param>
    /// <param name="weights">Optional per-column weights for the Procrustes step computing the base rotation.</param>
    /// <exception cref="ArgumentException">Thrown when the two frames have different dimensions.</exception>
    public SubspaceRotationComposer(
        Matrix<double> u,
        Matrix<double> v,
        double[]? weights = null
    )
    {
        if (u.RowCount != v.RowCount || u.ColumnCount != v.ColumnCount)
            throw new ArgumentException("Input subspaces must have identical dimensions.");

        VSpaceDimensions = u.RowCount;
        var k = u.ColumnCount;

        // ---------------------------------------------------------
        // 1. Compute optimal minimum-RMS subspace rotation
        //    (geodesic rotating each principal vector of U onto its
        //    partner in V; identity outside span(U) ∪ span(V))
        // ---------------------------------------------------------

        _baseRotation = u.GetOptimalEuclideanSubspaceRotationMatrix(v, weights);

        // ---------------------------------------------------------
        // 2. Determine the constrained subspace span(U) ∪ span(V):
        //    orthonormalize both frames, concatenate their bases and
        //    compute the rank of the n×2k matrix [Uo Vo] via SVD
        // ---------------------------------------------------------

        var Uo = u.OrthonormalizeColumns();
        var Vo = v.OrthonormalizeColumns();

        // Concatenate bases
        var UV = Matrix<double>.Build.Dense(
            VSpaceDimensions,
            2 * k
        );

        UV.SetSubMatrix(0, VSpaceDimensions, 0, k, Uo);
        UV.SetSubMatrix(0, VSpaceDimensions, k, k, Vo);

        // SVD to determine rank; σ₁ is the largest singular value, so the
        // threshold is relative: σᵢ > 10⁻⁹·σ₁ counts toward the rank
        var svdUV = UV.Svd();
        var singularValues = svdUV.S;

        var tolerance = 1e-9 * singularValues[0];
        var rank = singularValues.Count(s => s > tolerance);

        // Null-space dimension: the part of the space left completely
        // unconstrained by the mapping U → V
        _nullDim = VSpaceDimensions - rank;

        // ---------------------------------------------------------
        // 3. Extract the null-space basis: the singular-vector columns
        //    of U beyond the rank span the orthogonal complement of
        //    span(U) ∪ span(V)
        // ---------------------------------------------------------

        if (_nullDim > 0)
        {
            var L = svdUV.U;
            _nullBasis = L.SubMatrix(
                0,
                VSpaceDimensions,
                rank,
                _nullDim
            );
        }
        else
        {
            _nullBasis = null;
        }

        _normalDist = new Normal(0.0, 1.0);
    }

    /// <summary>
    /// Returns a random rotation matrix mapping the source subspace onto the target subspace.
    /// A Haar-distributed rotation Q is drawn in the null space (QR factorization of a
    /// Gaussian matrix, first column negated when det &lt; 0 to force det = +1), embedded into
    /// the full space as R_null = I + N·(Q − I)·Nᵀ (identity outside the null space), and
    /// composed with the base rotation: R = R_base·R_null.
    /// </summary>
    /// <returns>A random rotation matrix with R·span(u) = span(v).</returns>
    public Matrix<double> GetRandomRotationMatrix()
    {
        // Without SO(n) freedom in the null space the base rotation is the only solution
        if (!CanSample)
            return _baseRotation.Clone();

        // ---------------------------------------------------------
        // 1. Sample a Haar rotation Q in the d-dimensional null
        //    space: Gaussian d×d matrix, orthogonal factor of its
        //    QR factorization, det fixed to +1
        // ---------------------------------------------------------

        var randBlock =
            Matrix<double>.Build.Random(_nullDim, _nullDim, _normalDist);

        var qr = randBlock.QR();
        var qSub = qr.Q;

        // det(Q) = −1 would give a reflection; negate one column to
        // stay inside SO(d)
        if (qSub.Determinant() < 0)
        {
            var col = qSub.Column(0);
            qSub.SetColumn(0, col * -1.0);
        }

        // ---------------------------------------------------------
        // 2. Embed into the full space:
        //    R_null = I + N·(Q − I)·Nᵀ
        //    equals Q on span(N) and the identity on span(N)ᵀ⊥
        // ---------------------------------------------------------

        Debug.Assert(_nullBasis != null);

        var diff =
            qSub - Matrix<double>.Build.DenseIdentity(_nullDim);

        var correction =
            _nullBasis * diff * _nullBasis.Transpose();

        var rNull =
            Matrix<double>.Build.DenseIdentity(VSpaceDimensions)
            + correction;

        // ---------------------------------------------------------
        // 3. Compose with the base rotation: the random part acts
        //    after the constrained geodesic part
        // ---------------------------------------------------------

        return _baseRotation * rNull;
    }

    /// <summary>
    /// Returns the unique minimum-RMS subspace rotation mapping the source subspace onto the
    /// target subspace: the base rotation itself (identity on the orthogonal complement of
    /// span(u) ∪ span(v)), which minimises ∑ᵢ θᵢ² over all admissible rotations.
    /// </summary>
    /// <returns>The optimal rotation matrix.</returns>
    public Matrix<double> GetOptimalRotationMatrix()
    {
        return _baseRotation.Clone();
    }

    /// <summary>
    /// Returns the rotation-plane decomposition (planar rotation pairs with their angles) of
    /// a random rotation matrix mapping the source subspace onto the target subspace.
    /// </summary>
    /// <returns>The list of mutually orthogonal rotation planes.</returns>
    public IReadOnlyList<RotationPlane> GetRandomRotationPlanesList()
    {
        return GetRandomRotationMatrix().RotationMatrixToPlanes();
    }

    /// <summary>
    /// Returns the rotation-plane decomposition of the unique minimum-RMS subspace rotation
    /// mapping the source subspace onto the target subspace.
    /// </summary>
    /// <returns>The list of mutually orthogonal rotation planes.</returns>
    public IReadOnlyList<RotationPlane> GetOptimalRotationPlanesList()
    {
        return GetOptimalRotationMatrix().RotationMatrixToPlanes();
    }
}
