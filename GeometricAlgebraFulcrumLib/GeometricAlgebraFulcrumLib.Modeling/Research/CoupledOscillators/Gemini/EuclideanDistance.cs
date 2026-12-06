namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

public class EuclideanDistance : IDistanceMetric
{
    public double Calculate(double[] p1, double[] p2)
    {
        double sum = 0;
        for (var i = 0; i < p1.Length; i++)
            sum += Math.Pow(p1[i] - p2[i], 2);
        return Math.Sqrt(sum);
    }
}