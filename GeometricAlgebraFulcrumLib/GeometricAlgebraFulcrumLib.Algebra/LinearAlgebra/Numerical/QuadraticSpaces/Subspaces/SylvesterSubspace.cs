using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Bivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// A subspace (blade) of a Sylvester quadratic space, a real space whose symmetric metric M is non-degenerate
/// and may be indefinite. The blade is stored as a basis matrix B whose columns span it, together with a
/// weight w, so the multivector is w·(b₁ ∧ ⋯ ∧ bₖ). Inherits the weight, basis and GA operations from QuadraticSubspace.
/// </summary>
public sealed class SylvesterSubspace :
    QuadraticSubspace<SylvesterQuadraticSpace, SylvesterSubspace, SylvesterBivector, SylvesterSimilitude>
{
    /// <summary>Unary plus: returns the subspace unchanged.</summary>
    public static SylvesterSubspace operator +(SylvesterSubspace subspaceBase) => subspaceBase;

    /// <summary>Unary minus: returns the subspace with its weight negated.</summary>
    public static SylvesterSubspace operator -(SylvesterSubspace subspaceBase) => subspaceBase.Negative();

    /// <summary>Adds a real scalar to a scalar-grade subspace (see AddScalarSubspace).</summary>
    public static SylvesterSubspace operator +(SylvesterSubspace subspace1, double subspace2) => subspace1.AddScalarSubspace(subspace2);

    /// <summary>Adds a real scalar to a scalar-grade subspace; the scalar is on the left.</summary>
    public static SylvesterSubspace operator +(double subspace1, SylvesterSubspace subspace2) => subspace2.AddScalarSubspace(subspace1);

    /// <summary>Adds a vector to a vector-grade subspace (see AddVectorSubspace).</summary>
    public static SylvesterSubspace operator +(SylvesterSubspace subspace1, RealVector subspace2) => subspace1.AddVectorSubspace(subspace2);

    /// <summary>Adds a vector to a vector-grade subspace; the vector is on the left.</summary>
    public static SylvesterSubspace operator +(RealVector subspace1, SylvesterSubspace subspace2) => subspace2.AddVectorSubspace(subspace1);

    /// <summary>Adds two subspaces of the same grade (see AddSubspace).</summary>
    public static SylvesterSubspace operator +(SylvesterSubspace subspace1, SylvesterSubspace subspace2) => subspace1.AddSubspace(subspace2);

    /// <summary>Subtracts a real scalar from a scalar-grade subspace.</summary>
    public static SylvesterSubspace operator -(SylvesterSubspace subspace1, double subspace2) => subspace1.SubtractScalarSubspace(subspace2);

    /// <summary>Computes scalar minus subspace, obtained as (−subspace) + scalar.</summary>
    public static SylvesterSubspace operator -(double subspace1, SylvesterSubspace subspace2) => subspace2.Negative().AddScalarSubspace(subspace1);

    /// <summary>Subtracts a vector from a vector-grade subspace.</summary>
    public static SylvesterSubspace operator -(SylvesterSubspace subspace1, RealVector subspace2) => subspace1.SubtractVectorSubspace(subspace2);

    /// <summary>Computes vector minus subspace, obtained as (−subspace) + vector.</summary>
    public static SylvesterSubspace operator -(RealVector subspace1, SylvesterSubspace subspace2) => subspace2.Negative().AddVectorSubspace(subspace1);

    /// <summary>Subtracts one subspace from another of the same grade.</summary>
    public static SylvesterSubspace operator -(SylvesterSubspace subspace1, SylvesterSubspace subspace2) => subspace1.SubtractSubspace(subspace2);

    /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the left.</summary>
    public static SylvesterSubspace operator *(double scalar, SylvesterSubspace subspaceBase) => subspaceBase.Times(scalar);

    /// <summary>Scales the weight of the subspace by a real scalar, with the scalar on the right.</summary>
    public static SylvesterSubspace operator *(SylvesterSubspace subspaceBase, double scalar) => subspaceBase.Times(scalar);

    /// <summary>Divides the weight of the subspace by a real scalar.</summary>
    public static SylvesterSubspace operator /(SylvesterSubspace subspaceBase, double scalar) => subspaceBase.Divide(scalar);

    /// <summary>
    /// Internal constructor that forwards the space, basis, weight and orthonormality flag to the base class.
    /// </summary>
    internal SylvesterSubspace(SylvesterQuadraticSpace baseSpaceBase, RealMatrix basisVectors, double weight = 1, bool assumeOrthonormal = false)
        : base(baseSpaceBase, basisVectors, weight, assumeOrthonormal) { }

    /// <summary>
    /// Returns a basis of the subspace that is orthogonal with respect to the metric M, meaning that
    /// (b′ᵢ)ᵀ M b′ⱼ = 0 for i ≠ j. In a Euclidean space the stored basis already has this property.
    /// Otherwise the Gram matrix G = BᵀMB is diagonalized as G = W Λ Wᵀ, and the orthogonal basis is B·W.
    /// </summary>
    public RealMatrix GetMetricOrthogonalBasis()
    {
        if (BaseSpace.IsEuclidean) return BasisMatrix.Clone();

        // Eigen-decompose the symmetric Gram matrix; its eigenvectors are the rotation W that de-correlates the basis.
        var gram = MetricGramMatrix;
        var evd = gram.Evd(Symmetricity.Symmetric);
        var w = evd.EigenVectors;
        var orthogonalBasis = BasisMatrix * w;

        return orthogonalBasis;
    }

    /// <summary>
    /// Returns a metric-orthogonal basis of the subspace computed by modified Gram–Schmidt, delegated to the base space.
    /// </summary>
    public RealMatrix GetMetricOrthogonalBasisViaMgs()
    {
        return BaseSpace.GetMetricOrthogonalBasisViaMgs(BasisMatrix);
    }
}
