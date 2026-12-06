namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public interface IPhaseFunction
{
    double PhaseToState(double phase);

    double StateToPhase(double state);
}