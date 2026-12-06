using GeometricAlgebraFulcrumLib.Modeling.Calculus.Functions.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Calculus.Curves;

public class DifferentialCurve(IReadOnlyList<DifferentialFunction> scalarFunctions)
{
    public IReadOnlyList<DifferentialFunction> ScalarFunctions { get; } = scalarFunctions;


    public int Dimensions 
        => ScalarFunctions.Count;

    public DifferentialFunction this[int index] 
        => ScalarFunctions[index];
}