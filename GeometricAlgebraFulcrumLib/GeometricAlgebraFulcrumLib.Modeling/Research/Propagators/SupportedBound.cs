namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class SupportedBound(double value, IEnumerable<Assumption> justification)
    {
        public double Value { get; } = value;
        public HashSet<Assumption> Justification { get; } = [..justification];
    }
}