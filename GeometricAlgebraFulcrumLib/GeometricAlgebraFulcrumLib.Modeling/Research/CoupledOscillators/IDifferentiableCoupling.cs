namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public interface IDifferentiableCoupling
{
    double Value(double distance);
    void Update(double distance, bool synchronized, double lr);
}