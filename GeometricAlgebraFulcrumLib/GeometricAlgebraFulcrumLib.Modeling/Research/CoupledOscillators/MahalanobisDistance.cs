namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class MahalanobisDistance(double[] mean, double[,] covariance) : IDistanceMetric
{
    private double[,] covarianceInv = MatrixInverse(covariance);

    public double Distance(double[] x, double[] _)
    {
        var sum = 0.0;
        var d = mean.Length;

        for (var i = 0; i < d; i++)
        {
            for (var j = 0; j < d; j++)
            {
                sum += (x[i] - mean[i]) * covarianceInv[i, j] * (x[j] - mean[j]);
            }
        }
        return Math.Sqrt(sum);
    }

    private static double[,] MatrixInverse(double[,] A)
    {
        var n = A.GetLength(0);
        var result = new double[n, n];
        var copy = (double[,])A.Clone();

        for (var i = 0; i < n; i++)
            result[i, i] = 1.0;

        for (var i = 0; i < n; i++)
        {
            var diag = copy[i, i];
            for (var j = 0; j < n; j++)
            {
                copy[i, j] /= diag;
                result[i, j] /= diag;
            }

            for (var k = 0; k < n; k++)
            {
                if (k == i) continue;
                var factor = copy[k, i];
                for (var j = 0; j < n; j++)
                {
                    copy[k, j] -= factor * copy[i, j];
                    result[k, j] -= factor * result[i, j];
                }
            }
        }
        return result;
    }
}