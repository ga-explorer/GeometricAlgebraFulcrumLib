namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators;

public class Assumption(string name)
{
    public string Name { get; } = name;

    public override string ToString() => Name;
}