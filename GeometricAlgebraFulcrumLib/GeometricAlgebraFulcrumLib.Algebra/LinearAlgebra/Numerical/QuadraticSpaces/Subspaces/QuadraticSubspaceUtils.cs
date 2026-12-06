using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

using RealMatrix = Matrix<double>;

/// <summary>
/// Extension methods that convert real matrices into subspaces of each concrete quadratic space type, and that
/// combine sequences of subspaces by direct sum.
/// </summary>
public static class QuadraticSubspaceUtils
{
    /// <summary>
    /// Interprets the columns of a matrix as a basis and returns the corresponding subspace of a Euclidean space.
    /// </summary>
    /// <param name="basisVectors">The matrix whose columns are the basis vectors.</param>
    /// <param name="baseSpaceBase">The Euclidean space that the subspace belongs to.</param>
    /// <param name="weight">The scalar weight of the resulting blade.</param>
    /// <param name="assumeOrthogonal">When true, the basis is taken as already orthonormal.</param>
    public static EuclideanSubspace ToSubspace(this RealMatrix basisVectors, EuclideanQuadraticSpace baseSpaceBase, double weight = 1d, bool assumeOrthogonal = false)
    {
        return baseSpaceBase.Subspace(
            basisVectors,
            weight,
            assumeOrthogonal
        );
    }

    /// <summary>
    /// Interprets the columns of a matrix as a basis and returns the corresponding subspace of a canonical space.
    /// </summary>
    /// <param name="basisVectors">The matrix whose columns are the basis vectors.</param>
    /// <param name="baseSpaceBase">The canonical quadratic space that the subspace belongs to.</param>
    /// <param name="weight">The scalar weight of the resulting blade.</param>
    /// <param name="assumeOrthogonal">When true, the basis is taken as already orthonormal.</param>
    public static CanonicalSubspace ToSubspace(this RealMatrix basisVectors, CanonicalQuadraticSpace baseSpaceBase, double weight = 1d, bool assumeOrthogonal = false)
    {
        return baseSpaceBase.Subspace(
            basisVectors,
            weight,
            assumeOrthogonal
        );
    }

    /// <summary>
    /// Interprets the columns of a matrix as a basis and returns the corresponding subspace of a Sylvester space.
    /// </summary>
    /// <param name="basisVectors">The matrix whose columns are the basis vectors.</param>
    /// <param name="baseSpaceBase">The Sylvester quadratic space that the subspace belongs to.</param>
    /// <param name="weight">The scalar weight of the resulting blade.</param>
    /// <param name="assumeOrthogonal">When true, the basis is taken as already orthonormal.</param>
    public static SylvesterSubspace ToSubspace(this RealMatrix basisVectors, SylvesterQuadraticSpace baseSpaceBase, double weight = 1d, bool assumeOrthogonal = false)
    {
        return baseSpaceBase.Subspace(
            basisVectors,
            weight,
            assumeOrthogonal
        );
    }

    /// <summary>
    /// Computes the direct sum of a non-empty sequence of Euclidean subspaces, B₁ ⊕ B₂ ⊕ ⋯, by folding the
    /// first subspace together with the remaining ones.
    /// </summary>
    /// <param name="subspaceList">The subspaces to combine; at least one is required.</param>
    public static EuclideanSubspace DirectSum(this IEnumerable<EuclideanSubspace> subspaceList)
    {
        var subspaces = Materialize(subspaceList);
        return subspaces[0].DirectSum(subspaces[1..]);
    }

    /// <summary>
    /// Computes the direct sum of a non-empty sequence of canonical subspaces, B₁ ⊕ B₂ ⊕ ⋯.
    /// </summary>
    /// <param name="subspaceList">The subspaces to combine; at least one is required.</param>
    public static CanonicalSubspace DirectSum(this IEnumerable<CanonicalSubspace> subspaceList)
    {
        var subspaces = Materialize(subspaceList);
        return subspaces[0].DirectSum(subspaces[1..]);
    }

    /// <summary>
    /// Computes the direct sum of a non-empty sequence of Sylvester subspaces, B₁ ⊕ B₂ ⊕ ⋯.
    /// </summary>
    /// <param name="subspaceList">The subspaces to combine; at least one is required.</param>
    public static SylvesterSubspace DirectSum(this IEnumerable<SylvesterSubspace> subspaceList)
    {
        var subspaces = Materialize(subspaceList);
        return subspaces[0].DirectSum(subspaces[1..]);
    }

    /// <summary>
    /// Converts a sequence into an array so that it can be indexed, and checks its inputs.
    /// </summary>
    /// <exception cref="ArgumentNullException">The sequence is null.</exception>
    /// <exception cref="ArgumentException">The sequence is empty.</exception>
    private static T[] Materialize<T>(IEnumerable<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        // Reuse the input if it is already an array; otherwise copy it once.
        var array = source as T[] ?? source.ToArray();
        if (array.Length == 0)
            throw new ArgumentException("At least one subspace is required.", nameof(source));

        return array;
    }

    /// <summary>
    /// Interprets the columns of a matrix as a basis and returns the corresponding subspace of a Witt space.
    /// </summary>
    /// <param name="basisVectors">The matrix whose columns are the basis vectors.</param>
    /// <param name="baseSpaceBase">The Witt quadratic space that the subspace belongs to.</param>
    /// <param name="weight">The scalar weight of the resulting blade.</param>
    /// <param name="assumeOrthogonal">When true, the basis is taken as already orthonormal.</param>
    public static WittSubspace ToSubspace(this RealMatrix basisVectors, WittQuadraticSpace baseSpaceBase, double weight = 1d, bool assumeOrthogonal = false)
    {
        return baseSpaceBase.Subspace(
            basisVectors,
            weight,
            assumeOrthogonal
        );
    }

    /// <summary>
    /// Computes the direct sum of a non-empty sequence of Witt subspaces, B₁ ⊕ B₂ ⊕ ⋯.
    /// </summary>
    /// <param name="subspaceList">The subspaces to combine; at least one is required.</param>
    public static WittSubspace DirectSum(this IEnumerable<WittSubspace> subspaceList)
    {
        var subspaces = Materialize(subspaceList);
        return subspaces[0].DirectSum(subspaces[1..]);
    }
}
