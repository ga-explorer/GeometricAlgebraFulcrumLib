namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

public class DistanceCalculator(MetricType type)
{
    public double Calculate(double[] point, ExtendedOscillatorGroup targetGroup)
    {
        if (type == MetricType.Euclidean)
        {
            double sum = 0;
            for (var i = 0; i < point.Length; i++)
                sum += Math.Pow(point[i] - targetGroup.Mean[i], 2);
            return Math.Sqrt(sum);
        }
        else // Mahalanobis
        {
            var dims = point.Length;
            var diff = new double[dims];
            for (var i = 0; i < dims; i++) diff[i] = point[i] - targetGroup.Mean[i];

            // d^2 = diff^T * InverseCov * diff
            double distSq = 0;
            for (var i = 0; i < dims; i++)
            {
                double temp = 0;
                for (var j = 0; j < dims; j++)
                {
                    temp += diff[j] * targetGroup.InverseCovariance.Data[j, i];
                }
                distSq += temp * diff[i];
            }

            // Numerical safety
            return Math.Sqrt(Math.Max(0, distSq));
        }
    }
}