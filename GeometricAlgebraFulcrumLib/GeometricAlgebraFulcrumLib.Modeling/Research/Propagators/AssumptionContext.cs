namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class AssumptionContext
    {
        private readonly HashSet<Assumption> _enabled = [];

        public void Enable(Assumption assumption)
            => _enabled.Add(assumption);

        public void Disable(Assumption assumption)
            => _enabled.Remove(assumption);

        public bool IsEnabled(Assumption assumption)
            => _enabled.Contains(assumption);

        public HashSet<Assumption> Enabled => [.._enabled];
    }
}