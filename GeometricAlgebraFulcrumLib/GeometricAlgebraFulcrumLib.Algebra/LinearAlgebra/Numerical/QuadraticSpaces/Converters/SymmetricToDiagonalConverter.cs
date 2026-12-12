using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Converters;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Facilitates the transformation of geometric objects between a Symmetric Bilinear Space
/// and an equivalent Diagonal Bilinear Space using Eigen-decomposition.
/// </summary>
public class SymmetricToDiagonalConverter
{
    public SylvesterQuadraticSpace SymmetricSpaceBase { get; }

    public CanonicalQuadraticSpace DiagonalSpaceBase { get; }


    // V is the matrix of eigenvectors. V^T is the forward transform.
    private readonly RealMatrix _forwardTransform; // V^T
    private readonly RealMatrix _reverseTransform; // V


    public SymmetricToDiagonalConverter(SylvesterQuadraticSpace symmetricSpaceBase)
    {
        ArgumentNullException.ThrowIfNull(symmetricSpaceBase);

        SymmetricSpaceBase = symmetricSpaceBase;

        // 1. Perform Eigen-decomposition: M = V * D * V^T
        var evd = symmetricSpaceBase.MetricMatrix.Evd();

        // 2. Extract Diagonal Matrix D and Orthogonal Matrix V
        var eigenvalues = evd.EigenValues.Real(); // M is symmetric, eigenvalues are real
        _reverseTransform = evd.EigenVectors;
        _forwardTransform = _reverseTransform.Transpose();

        // 3. V is orthogonal, so the map is exact only for eigenvalues -1, 0 or +1. Snap them to exact signs, which is
        //    what a CanonicalQuadraticSpace may hold, and reject any other metric.
        var tolerance = symmetricSpaceBase.Tolerances.Equivalence;
        var signs = new double[eigenvalues.Count];

        for (var i = 0; i < eigenvalues.Count; i++)
        {
            var lambda = eigenvalues[i];

            if (Math.Abs(lambda) <= tolerance)
            {
                signs[i] = 0.0;
                continue;
            }

            if (Math.Abs(Math.Abs(lambda) - 1.0) > tolerance)
                throw new InvalidOperationException(
                    "The metric eigenvalues must be -1, 0 or +1; use SymmetricToInertiaConverter for other metrics."
                );

            signs[i] = lambda > 0.0 ? 1.0 : -1.0;
        }

        // 4. Create the corresponding Diagonal Space
        DiagonalSpaceBase = CanonicalQuadraticSpace.Canonical(signs, symmetricSpaceBase.Tolerances);
    }

    // -------------------------------------------------------------------------
    // Vector Transformations
    // -------------------------------------------------------------------------

    public RealVector ToDiagonal(RealVector symVector) => _forwardTransform * symVector;

    public RealVector ToSymmetric(RealVector diagVector) => _reverseTransform * diagVector;

    // -------------------------------------------------------------------------
    // Subspace (Subspace) Transformations
    // -------------------------------------------------------------------------

    public CanonicalSubspace ToDiagonal(SylvesterSubspace symSubspaceBase)
    {
        var diagBasis = _forwardTransform * symSubspaceBase.BasisMatrix;

        return new CanonicalSubspace(
            DiagonalSpaceBase,
            diagBasis,
            symSubspaceBase.Weight,
            true // Orthogonality of V preserves Euclidean orthonormality of storage basis
        );
    }

    public SylvesterSubspace ToSymmetric(CanonicalSubspace diagSubspaceBase)
    {
        var symBasis = _reverseTransform * diagSubspaceBase.BasisMatrix;
        return new SylvesterSubspace(
            SymmetricSpaceBase,
            symBasis,
            diagSubspaceBase.Weight,
            true
        );
    }

    // -------------------------------------------------------------------------
    // Similarity Map Transformations
    // -------------------------------------------------------------------------

    public CanonicalSimilitude ToDiagonal(SylvesterSimilitude symMap)
    {
        // A similarity map is a sequence of reflections in normals n_i.
        // Transforming each normal preserves the sequence's geometric effect.
        var diagNormals = _forwardTransform * symMap.ReflectionVectorsMatrix;

        return DiagonalSpaceBase.Similitude(
            diagNormals,
            symMap.ScalingFactor
        );
    }

    public SylvesterSimilitude ToSymmetric(CanonicalSimilitude diagMap)
    {
        var symNormals = _reverseTransform * diagMap.ReflectionVectorsMatrix;

        return SymmetricSpaceBase.Similitude(
            symNormals,
            diagMap.ScalingFactor
        );
    }
}
