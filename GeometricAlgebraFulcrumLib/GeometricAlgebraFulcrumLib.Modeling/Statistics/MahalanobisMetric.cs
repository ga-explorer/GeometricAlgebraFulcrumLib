using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Factorization;

// Required for CovarianceMatrix

namespace GeometricAlgebraFulcrumLib.Modeling.Statistics;

public class MahalanobisMetric
{
    /// <summary>
    /// Creates a MahalanobisMetric with optional Tikhonov regularization (shrinkage).
    /// </summary>
    public static MahalanobisMetric FromSamples(IEnumerable<Vector<double>> samples, double alpha = 1e-6)
    {
        // Statistics.CovarianceMatrix accepts IEnumerable<IEnumerable<double>>, 
        // which Vector<double> implements.
        var covariance = samples.GetCovarianceMatrix();
        
        if (alpha > 0)
        {
            // Sigma_reg = Sigma + alpha * I
            var identity = Matrix<double>.Build.DiagonalIdentity(covariance.RowCount);
            covariance += (alpha * identity);
        }

        return new MahalanobisMetric(
            covariance, 
            NumericalLinearAlgebraTolerances.FromDimensions(covariance.Size())
        );
    }

    /// <summary>
    /// A more advanced "Ledoit-Wolf" style shrinkage approach 
    /// that scales alpha based on the average eigenvalue (trace).
    /// </summary>
    public static MahalanobisMetric FromSamplesRobust(IEnumerable<Vector<double>> samples)
    {
        var cov = samples.GetCovarianceMatrix();
        
        // Use a fraction of the average variance as the shrinkage factor
        // Trace / RowCount is the average variance of the features.
        var alpha = (cov.Trace() / cov.RowCount) * 0.01; 
        
        var identity = Matrix<double>.Build.DiagonalIdentity(cov.RowCount);
        var robustCov = cov + (alpha * identity);

        return new MahalanobisMetric(
            robustCov, 
            NumericalLinearAlgebraTolerances.FromDimensions(robustCov.Size())
        );
    }


    private readonly Matrix<double> _covariance;
    private readonly Cholesky<double> _cholesky;

    
    public MahalanobisMetric(Matrix<double> covariance, NumericalLinearAlgebraTolerances tolerances)
    {
        // 1. Validate the Covariance matrix using our extension method
        if (!covariance.IsSymmetricPositiveDefinite(true, tolerances))
            throw new ArgumentException("Invalid covariance matrix: Matrix must be symmetric and positive definite.");

        _covariance = covariance;
        
        // 2. Pre-calculate Cholesky decomposition: Sigma = L * L^T
        _cholesky = covariance.Cholesky();
    }

    /// <summary>
    /// Computes the Mahalanobis distance: sqrt((u-v)^T * Sigma^-1 * (u-v))
    /// </summary>
    public double Distance(Vector<double> u, Vector<double> v)
    {
        var diff = u - v;

        // Optimized approach:
        // We solve L * y = diff. 
        // The distance is the L2 norm of y.
        // This is equivalent to sqrt(diff^T * (L*L^T)^-1 * diff)
        var y = _cholesky.Factor.Solve(diff);
        
        return y.Norm(2);
    }

    /// <summary>
    /// "Whitens" a vector: transforms it into the decorrelated space.
    /// If you calculate the Euclidean distance between two projected vectors,
    /// it is identical to the Mahalanobis distance between the original vectors.
    /// </summary>
    public Vector<double> Project(Vector<double> v)
    {
        // Projects v into the space where the covariance is Identity.
        // y = L^-1 * v
        return _cholesky.Factor.Solve(v);
    }
}