namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators;

public sealed class SupportedValue<T>(T value, IEnumerable<Assumption> justification)
    where T : IEquatable<T>
{
    public T Value { get; } = value;
    public HashSet<Assumption> Justification { get; } = [..justification];

    public override string ToString()
        => $"{Value} ⟵ {{{string.Join(", ", Justification)}}}";
}