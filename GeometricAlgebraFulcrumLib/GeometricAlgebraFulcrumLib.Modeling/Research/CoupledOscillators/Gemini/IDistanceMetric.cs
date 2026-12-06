namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators.Gemini;

/// <summary>
/// Defines the metric used to calculate dissimilarity between data points.
/// Default implementation uses L1 Norm as suggested in the paper[cite: 431].
/// </summary>
public interface IDistanceMetric
{
    double Calculate(double[] p1, double[] p2);
}