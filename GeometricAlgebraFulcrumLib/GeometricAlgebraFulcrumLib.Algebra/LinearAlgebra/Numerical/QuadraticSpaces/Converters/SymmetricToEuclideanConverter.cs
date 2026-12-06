using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Converters;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Facilitates the transformation of geometric objects between a Symmetric Bilinear Space
/// and an equivalent Euclidean Bilinear Space using Eigen-decomposition.
/// </summary>
public class SymmetricToEuclideanConverter
{
    public SylvesterQuadraticSpace SymmetricSpaceBase { get; }

    public EuclideanQuadraticSpace EuclideanSpaceBase { get; }


    // V is the matrix of eigenvectors. V^T is the forward transform.
    private readonly RealMatrix _forwardTransform; // V^T
    private readonly RealMatrix _reverseTransform; // V


    public SymmetricToEuclideanConverter(SylvesterQuadraticSpace symmetricSpaceBase)
    {
        SymmetricSpaceBase = symmetricSpaceBase;

        // 1. Perform Eigen-decomposition: M = V * D * V^T
        var evd = symmetricSpaceBase.MetricMatrix.Evd();

        // 2. Extract Euclidean Matrix D and Orthogonal Matrix V
        var eigenvalues = evd.EigenValues.Real(); // M is symmetric, eigenvalues are real

        if (!eigenvalues.All(x => x.IsNearOne(symmetricSpaceBase.Tolerances.Equivalence)))
            throw new InvalidOperationException();

        _reverseTransform = evd.EigenVectors;
        _forwardTransform = _reverseTransform.Transpose();

        // 3. Create the corresponding Euclidean Space
        EuclideanSpaceBase = EuclideanQuadraticSpace.Euclidean(symmetricSpaceBase.Dimensions, symmetricSpaceBase.Tolerances);
    }

    // -------------------------------------------------------------------------
    // Vector Transformations
    // -------------------------------------------------------------------------

    public RealVector ToEuclidean(RealVector symVector) => _forwardTransform * symVector;

    public RealVector ToSymmetric(RealVector diagVector) => _reverseTransform * diagVector;

    // -------------------------------------------------------------------------
    // Subspace (Subspace) Transformations
    // -------------------------------------------------------------------------

    public EuclideanSubspace ToEuclidean(SylvesterSubspace symSubspaceBase)
    {
        var diagBasis = _forwardTransform * symSubspaceBase.BasisMatrix;

        return new EuclideanSubspace(
            EuclideanSpaceBase,
            diagBasis,
            symSubspaceBase.Weight,
            true // Orthogonality of V preserves Euclidean orthonormality of storage basis
        );
    }

    public SylvesterSubspace ToSymmetric(EuclideanSubspace diagSubspaceBase)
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

    public EuclideanSimilitude ToEuclidean(SylvesterSimilitude symMap)
    {
        // A similarity map is a sequence of reflections in normals n_i.
        // Transforming each normal preserves the sequence's geometric effect.
        var diagNormals = _forwardTransform * symMap.ReflectionVectorsMatrix;

        return EuclideanSpaceBase.Similitude(
            diagNormals,
            symMap.ScalingFactor
        );
    }

    public SylvesterSimilitude ToSymmetric(EuclideanSimilitude diagMap)
    {
        var symNormals = _reverseTransform * diagMap.ReflectionVectorsMatrix;

        return SymmetricSpaceBase.Similitude(
            symNormals,
            diagMap.ScalingFactor
        );
    }
}