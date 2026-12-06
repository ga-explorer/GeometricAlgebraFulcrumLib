using System.Diagnostics;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;

public class FrameRotationComposer
{
    private readonly Matrix<double> _baseRotation;
    private readonly Matrix<double>? _nullBasis;
    private readonly int _nullDim;

    // Random number generator for the rotation sampling
    private readonly IContinuousDistribution _normalDist;

    public int VSpaceDimensions { get; }

    /// <summary>
    /// Checks if sampling is possible (are there free degrees of freedom?)
    /// </summary>
    public bool CanSample 
        => _nullDim >= 2;


    /// <summary>
    /// Initializes the sampler. Throws if no valid rotation exists between U and V.
    /// </summary>
    /// <param name="u">Source vectors (n x m)</param>
    /// <param name="v">Target vectors (n x m)</param>
    public FrameRotationComposer(Matrix<double> u, Matrix<double> v)
    {
        VSpaceDimensions = u.RowCount;
        var m = u.ColumnCount;

        if (v.RowCount != VSpaceDimensions || v.ColumnCount != m)
            throw new ArgumentException("Dimensions of U and V must match.");

        // -------------------------------------------------------
        // 1. Compute Base Rotation (Updated with Adaptive Regularization)
        // -------------------------------------------------------
        
        // Compute Cross-Covariance M = V * U^T
        var crossCovariance = v * u.Transpose();

        // --- Adaptive Regularization Start ---
        // Calculate the scale of the matrix to determine appropriate noise floor.
        // FrobeniusNorm is robust: sqrt(sum(x_ij^2))
        var matrixScale = crossCovariance.FrobeniusNorm();

        // Guard against zero-matrix (perfectly coincident or zero vectors)
        if (matrixScale < 1e-16) matrixScale = 1.0;

        // Use a factor slightly above machine epsilon (1e-16 for double).
        // 1e-12 ensures the Identity bias dominates numerical noise 
        // but implies 0.0000000001% distortion to valid data.
        var epsilon = matrixScale * 1e-12;

        for (var i = 0; i < VSpaceDimensions; i++)
        {
            crossCovariance[i, i] += epsilon;
        }
        // --- Adaptive Regularization End ---

        var svdM = crossCovariance.Svd();
        var w = svdM.U;
        var zt = svdM.VT;
        
        // Ensure determinant is +1 for the base rotation
        var det = (w * zt).Determinant();
        
        // Fix reflection if necessary
        if (det < 0)
        {
            // Robustly find the index of the smallest singular value
            // (Standard SVD sorts them, but explicit check is safer and matches your optimization logic)
            var singularValues = svdM.S;
            var minIndex = 0;
            var minVal = singularValues[0];

            for (var k = 1; k < VSpaceDimensions; k++)
            {
                if (singularValues[k] < minVal)
                {
                    minVal = singularValues[k];
                    minIndex = k;
                }
            }

            // Flip the column corresponding to the smallest singular value
            var col = w.Column(minIndex);
            w.SetColumn(minIndex, col * -1.0);
        }
        
        _baseRotation = w * zt;

        // -------------------------------------------------------
        // 2. Identify the Locked Subspace and Null Space
        // -------------------------------------------------------
        // We analyze U to find which dimensions are constrained.
        // SVD of U: U = L * S * R^T.
        // Columns of L corresponding to non-zero singular values are the Locked Subspace.
        // Columns of L corresponding to zero singular values are the Null Space.
        var svdU = u.Svd(); // ComputeFull = true to get full basis L
        var l = svdU.U;
        var s = svdU.S;

        // Determine rank (tolerance for "zero" singular values)
        var tolerance = 1e-9 * s[0]; // Simple relative tolerance
        var rank = s.Count(t => t > tolerance);

        _nullDim = VSpaceDimensions - rank;

        // If null dimension is < 2, we cannot freely rotate (0D is unique, 1D is fixed axis in SO(n))
        // Note: In SO(n), n-rank must be >= 2 to have continuous rotational freedom. 
        // If n-rank == 1, the "rotation" is locked because you can't flip the last axis without flipping determinant.
        // Extract the basis vectors for the null space (last _nullDim columns of L)
        _nullBasis = _nullDim > 0 
            ? l.SubMatrix(0, VSpaceDimensions, rank, _nullDim) 
            : null;

        _normalDist = new Normal(0.0, 1.0);
    }


    /// <summary>
    /// Returns a new random rotation matrix Q such that Q*u_i approx v_i.
    /// </summary>
    public Matrix<double> GetRandomRotationMatrix()
    {
        // If no freedom, return the unique base solution
        if (!CanSample) return _baseRotation;

        // 1. Generate a random rotation in the Null Space (size nullDim x nullDim)
        // We use QR decomposition of a random Gaussian matrix (Haar measure)
        var randBlock = 
            Matrix<double>.Build.Random(_nullDim, _nullDim, _normalDist);
        
        var qr = randBlock.QR();
        var qSub = qr.Q;

        // Ensure Q_sub is a proper rotation (det = 1), not a reflection
        if (qSub.Determinant() < 0)
        {
            // Flip sign of first column to fix determinant
            var firstCol = qSub.Column(0);
            qSub.SetColumn(0, firstCol * -1.0);
        }

        // 2. Embed this subspace rotation into the full space
        // R_null = I + N * (Q_sub - I) * N^T
        // This effectively rotates the null space basis N by Q_sub and leaves the rest alone.
        
        var iSub = Matrix<double>.Build.DenseIdentity(_nullDim);
        var diff = qSub - iSub;
        
        // Projection term: N * (Q_sub - I) * N^T
        Debug.Assert(_nullBasis != null, nameof(_nullBasis) + " != null");
        var correction = _nullBasis * diff * _nullBasis.Transpose();

        // 3. Combine with Base Rotation
        // The correction is applied "on the right" (in the domain),
        // effectively rotating the null-space components of the input basis 
        // before the base rotation maps everything to the target.
        // Since U lies entirely in the orthogonal complement of N, this correction 
        // acts as Identity on U.
        
        var rNullFull = 
            Matrix<double>.Build.DenseIdentity(VSpaceDimensions) + correction;
        
        return _baseRotation * rNullFull;
    }

    /// <summary>
    /// Returns an optimal rotation matrix Q such that Q*u_i approx v_i and the RMS
    /// of the plane rotation angles is minimum
    /// </summary>
    /// <returns></returns>
    public Matrix<double> GetOptimalRotationMatrix()
    {
        return _baseRotation.Clone();
    }

    public IReadOnlyList<RotationPlane> GetRandomRotationPlanesList()
    {
        return GetRandomRotationMatrix().RotationMatrixToPlanes();
    }
    
    public IReadOnlyList<RotationPlane> GetOptimalRotationPlanesList()
    {
        return GetRandomRotationMatrix().RotationMatrixToPlanes();
    }
}

//using System.Diagnostics;
//using MathNet.Numerics.Distributions;
//using MathNet.Numerics.LinearAlgebra;

//namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;

//public class ConstrainedRotationSampler
//{
//    private readonly Matrix<double> _baseRotation;
//    private readonly Matrix<double>? _nullBasis;
//    private readonly int _nullDim;

//    // Random number generator for the rotation sampling
//    private readonly IContinuousDistribution _normalDist;


//    public int VSpaceDimensions { get; }

//    /// <summary>
//    /// Checks if sampling is possible (are there free degrees of freedom?)
//    /// </summary>
//    public bool CanSample 
//        => _nullDim >= 2;


//    /// <summary>
//    /// Initializes the sampler. Throws if no valid rotation exists between U and V.
//    /// </summary>
//    /// <param name="u">Source vectors (n x m)</param>
//    /// <param name="v">Target vectors (n x m)</param>
//    public ConstrainedRotationSampler(Matrix<double> u, Matrix<double> v)
//    {
//        VSpaceDimensions = u.RowCount;
//        var m = u.ColumnCount;

//        if (v.RowCount != VSpaceDimensions || v.ColumnCount != m)
//            throw new ArgumentException("Dimensions of U and V must match.");

//        // 1. Compute Base Rotation (Procrustes)
//        // M = V * U^T
//        var M = v * u.Transpose();
//        var svdM = M.Svd();
        
//        // Ensure determinant is +1 for the base rotation
//        var w = svdM.U;
//        var zt = svdM.VT;
//        var det = (w * zt).Determinant();
        
//        // Fix reflection if necessary
//        if (det < 0)
//        {
//            var lastCol = w.Column(VSpaceDimensions - 1);
//            w.SetColumn(VSpaceDimensions - 1, lastCol * -1.0);
//        }
        
//        _baseRotation = w * zt;

//        // 2. Identify the Locked Subspace and Null Space
//        // We analyze U to find which dimensions are constrained.
//        // SVD of U: U = L * S * R^T.
//        // Columns of L corresponding to non-zero singular values are the Locked Subspace.
//        // Columns of L corresponding to zero singular values are the Null Space.
//        var svdU = u.Svd(true); // ComputeFull = true to get full basis L
//        var l = svdU.U;
//        var s = svdU.S;

//        // Determine rank (tolerance for "zero" singular values)
//        var tolerance = 1e-9 * s[0]; // Simple relative tolerance
//        var rank = s.Count(t => t > tolerance);

//        _nullDim = VSpaceDimensions - rank;

//        // If null dimension is < 2, we cannot freely rotate (0D is unique, 1D is fixed axis in SO(n))
//        // Note: In SO(n), n-rank must be >= 2 to have continuous rotational freedom. 
//        // If n-rank == 1, the "rotation" is locked because you can't flip the last axis without flipping determinant.
//        // Extract the basis vectors for the null space (last _nullDim columns of L)
//        _nullBasis = _nullDim > 0 
//            ? l.SubMatrix(0, VSpaceDimensions, rank, _nullDim) 
//            : null;

//        _normalDist = new Normal(0.0, 1.0);
//    }


//    /// <summary>
//    /// Returns a new random rotation matrix Q such that Q*u_i approx v_i.
//    /// </summary>
//    public Matrix<double> GetRandomRotationMatrix()
//    {
//        // If no freedom, return the unique base solution
//        if (!CanSample) return _baseRotation;

//        // 1. Generate a random rotation in the Null Space (size nullDim x nullDim)
//        // We use QR decomposition of a random Gaussian matrix (Haar measure)
//        var randBlock = 
//            Matrix<double>.Build.Random(_nullDim, _nullDim, _normalDist);
        
//        var qr = randBlock.QR();
//        var qSub = qr.Q;

//        // Ensure Q_sub is a proper rotation (det = 1), not a reflection
//        if (qSub.Determinant() < 0)
//        {
//            // Flip sign of first column to fix determinant
//            var firstCol = qSub.Column(0);
//            qSub.SetColumn(0, firstCol * -1.0);
//        }

//        // 2. Embed this subspace rotation into the full space
//        // R_null = I + N * (Q_sub - I) * N^T
//        // This effectively rotates the null space basis N by Q_sub and leaves the rest alone.
        
//        var iSub = Matrix<double>.Build.DenseIdentity(_nullDim);
//        var diff = qSub - iSub;
        
//        // Projection term: N * (Q_sub - I) * N^T
//        Debug.Assert(_nullBasis != null, nameof(_nullBasis) + " != null");
//        var correction = _nullBasis * diff * _nullBasis.Transpose();

//        // 3. Combine with Base Rotation
//        // The correction is applied "on the right" (in the domain),
//        // effectively rotating the null-space components of the input basis 
//        // before the base rotation maps everything to the target.
//        // Since U lies entirely in the orthogonal complement of N, this correction 
//        // acts as Identity on U.
        
//        var rNullFull = 
//            Matrix<double>.Build.DenseIdentity(VSpaceDimensions) + correction;
        
//        return _baseRotation * rNullFull;
//    }

//    public IReadOnlyList<PlaneRotation> GetRandomRotationPlanesList()
//    {
//        return GetRandomRotationMatrix().RotationMatrixToPlanes();
//    }
//}