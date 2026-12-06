namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class WeightedAssumption : Assumption
    {
        public double Weight { get; }

        public WeightedAssumption(string name, double weight)
            : base(name)
        {
            if (weight <= 0 || weight > 1)
                throw new ArgumentOutOfRangeException(nameof(weight));

            Weight = weight;
        }

        public override string ToString()
            => $"{Name} (p={Weight})";
    }
}
