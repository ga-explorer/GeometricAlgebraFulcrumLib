namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class ConcavePhaseFunction(double b = 3.0) : IPhaseFunction
{
    private readonly double expBMinus1 = Math.Exp(b) - 1.0;

    public double PhaseToState(double phase)
    {
        return Math.Log(1.0 + expBMinus1 * phase) / b;
    }

    public double StateToPhase(double state)
    {
        return (Math.Exp(b * state) - 1.0) / expBMinus1;
    }
}