namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class NumericContradiction(IEnumerable<Assumption> causes)
    {
        public HashSet<Assumption> Causes { get; } = [..causes];

        public override string ToString()
            => $"Contradiction caused by: {string.Join(", ", Causes)}";
    }
}
