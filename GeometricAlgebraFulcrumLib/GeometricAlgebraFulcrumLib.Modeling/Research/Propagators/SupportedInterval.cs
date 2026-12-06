namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    /// <summary>
    /// Interval with dependency-tracked bounds.
    /// </summary>
    public sealed partial class SupportedInterval : SupportedInfo<double>
    {
        public SupportedBound Lower { get; }
        public SupportedBound Upper { get; }

        public SupportedInterval(SupportedBound lower, SupportedBound upper)
        {
            if (lower.Value > upper.Value)
                throw new InvalidOperationException("Contradictory interval.");

            Lower = lower;
            Upper = upper;
        }

        public bool IsEmpty => false;
        public bool IsContradiction => false;

        public IInfo<double> Merge(IInfo<double> other)
        {
            if (other is not SupportedInterval o)
                throw new InvalidOperationException("Incompatible info.");

            var lower = o.Lower.Value > Lower.Value ? o.Lower : Lower;
            var upper = o.Upper.Value < Upper.Value ? o.Upper : Upper;

            return new SupportedInterval(lower, upper);
        }

        public bool IsContradictory(out NumericContradiction contradiction)
        {
            if (Lower.Value <= Upper.Value)
            {
                contradiction = null!;
                return false;
            }

            contradiction = new NumericContradiction(
                Lower.Justification.Concat(Upper.Justification));

            return true;
        }

        public override string ToString()
            => $"[{Lower.Value}, {Upper.Value}]";
    }
}