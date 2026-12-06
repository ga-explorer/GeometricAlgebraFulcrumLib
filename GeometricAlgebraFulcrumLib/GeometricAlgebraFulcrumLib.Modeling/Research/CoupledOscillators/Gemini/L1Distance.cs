namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

public class L1Distance : IDistanceMetric
{
    public double Calculate(double[] p1, double[] p2)
    {
        double sum = 0;
        for (var i = 0; i < p1.Length; i++)
            sum += Math.Abs(p1[i] - p2[i]);
        return sum;
    }
}