namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public interface IAdaptivePrototype
{
    double[] Center { get; }
    void Update(IEnumerable<double[]> samples);
}