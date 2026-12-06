using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Similitudes;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Converters;

using RealMatrix = Matrix<double>;
using RealVector = Vector<double>;

/// <summary>
/// Facilitates the transformation of geometric objects between a general Symmetric Bilinear Space
/// and a congruent Diagonal Space with entries in {-1, 0, 1} based on Sylvester's Law of Inertia.
/// </summary>
public class SymmetricToInertiaConverter
{
    public SylvesterQuadraticSpace SymmetricSpaceBase { get; }

    public CanonicalQuadraticSpace InertiaSpaceBase { get; }

    // P^-1 is the forward transform (Symmetric -> Inertia)
    private readonly RealMatrix _forwardTransform;

    // P is the reverse transform (Inertia -> Symmetric)
    private readonly RealMatrix _reverseTransform;


    public SymmetricToInertiaConverter(SylvesterQuadraticSpace symmetricSpaceBase, double zeroTolerance = 1e-12)
    {
        SymmetricSpaceBase = symmetricSpaceBase;
        var n = symmetricSpaceBase.Dimensions;

        // 1. Perform Eigen-decomposition of the metric matrix M
        var evd = symmetricSpaceBase.MetricMatrix.Evd(Symmetricity.Symmetric);

        var V = evd.EigenVectors;
        var eigenvalues = evd.EigenValues.Real();

        var dDiagonal = new double[n];
        var sDiagonal = new double[n];
        var sInvDiagonal = new double[n];

        for (var i = 0; i < n; i++)
        {
            var lambda = eigenvalues[i];

            if (Math.Abs(lambda) <= zeroTolerance)
            {
                // Null/Degenerate dimension
                dDiagonal[i] = 0;
                sDiagonal[i] = 1.0;
                sInvDiagonal[i] = 1.0;
            }
            else if (lambda > 0)
            {
                // Positive dimension
                dDiagonal[i] = 1.0;
                sDiagonal[i] = 1.0 / Math.Sqrt(lambda);
                sInvDiagonal[i] = Math.Sqrt(lambda);
            }
            else
            {
                // Negative dimension
                dDiagonal[i] = -1.0;
                sDiagonal[i] = 1.0 / Math.Sqrt(-lambda);
                sInvDiagonal[i] = Math.Sqrt(-lambda);
            }
        }

        // 2. Create the target Inertia Space with {-1, 0, 1} metric
        InertiaSpaceBase = CanonicalQuadraticSpace.Canonical(
            RealVector.Build.Dense(dDiagonal),
            symmetricSpaceBase.Tolerances
        );

        // 3. Compute Reverse Map P = V * S
        // Optimized: Column scaling instead of full matrix multiplication
        _reverseTransform = V.Clone();
        for (var j = 0; j < n; j++)
        {
            var scale = sDiagonal[j];
            if (Math.Abs(scale - 1.0) < 1e-15) continue;

            for (var i = 0; i < n; i++)
            {
                _reverseTransform[i, j] *= scale;
            }
        }

        // 4. Compute Forward Map P^-1 = S^-1 * V^T
        // Optimized: Row scaling instead of full matrix multiplication
        _forwardTransform = V.Transpose();
        for (var i = 0; i < n; i++)
        {
            var scale = sInvDiagonal[i];
            if (Math.Abs(scale - 1.0) < 1e-15) continue;

            for (var j = 0; j < n; j++)
            {
                _forwardTransform[i, j] *= scale;
            }
        }
    }

    // -------------------------------------------------------------------------
    // Vector Transformations
    // -------------------------------------------------------------------------

    public RealVector ToInertia(RealVector symVector)
        => _forwardTransform * symVector;

    public RealVector ToSymmetric(RealVector inertiaVector)
        => _reverseTransform * inertiaVector;

    // -------------------------------------------------------------------------
    // Subspace (Subspace) Transformations
    // -------------------------------------------------------------------------

    public CanonicalSubspace ToInertia(SylvesterSubspace symSubspaceBase)
    {
        var diagBasis = _forwardTransform * symSubspaceBase.BasisMatrix;

        return new CanonicalSubspace(
            InertiaSpaceBase,
            diagBasis,
            symSubspaceBase.Weight,
            assumeOrthonormal: false // P^-1 is not an orthogonal matrix
        );
    }

    public SylvesterSubspace ToSymmetric(CanonicalSubspace inertiaSubspaceBase)
    {
        var symBasis = _reverseTransform * inertiaSubspaceBase.BasisMatrix;

        return new SylvesterSubspace(
            SymmetricSpaceBase,
            symBasis,
            inertiaSubspaceBase.Weight,
            assumeOrthonormal: false // P is not an orthogonal matrix
        );
    }

    // -------------------------------------------------------------------------
    // Similarity Map Transformations
    // -------------------------------------------------------------------------

    public CanonicalSimilitude ToInertia(SylvesterSimilitude symMap)
    {
        // Reflections are mapped by applying the forward transform to the normal vectors
        var diagNormals = _forwardTransform * symMap.ReflectionVectorsMatrix;

        return InertiaSpaceBase.Similitude(
            diagNormals,
            symMap.ScalingFactor
        );
    }

    public SylvesterSimilitude ToSymmetric(CanonicalSimilitude inertiaMap)
    {
        var symNormals = _reverseTransform * inertiaMap.ReflectionVectorsMatrix;

        return SymmetricSpaceBase.Similitude(
            symNormals,
            inertiaMap.ScalingFactor
        );
    }
}