namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    /// <summary>
    /// Closed interval [Min, Max].
    /// </summary>
    public sealed class Interval : IInfo<double>
    {
        public double Min { get; }
        public double Max { get; }

        public static Interval Whole => new Interval(double.NegativeInfinity, double.PositiveInfinity);

        public Interval(double min, double max)
        {
            if (min > max)
                throw new InvalidOperationException("Empty interval.");

            Min = min;
            Max = max;
        }

        public bool IsEmpty => false;
        public bool IsContradiction => false;

        public IInfo<double> Merge(IInfo<double> other)
        {
            if (other is not Interval o)
                throw new InvalidOperationException("Incompatible info.");

            var min = Math.Max(Min, o.Min);
            var max = Math.Min(Max, o.Max);

            if (min > max)
                throw new InvalidOperationException("Contradiction.");

            if (min == Min && max == Max)
                return this;

            return new Interval(min, max);
        }

        public override string ToString()
            => $"[{Min}, {Max}]";
    }
}
