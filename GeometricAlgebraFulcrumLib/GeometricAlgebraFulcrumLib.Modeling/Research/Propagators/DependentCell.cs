namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class DependentCell<T>(Scheduler scheduler, AssumptionContext context)
        where T : IEquatable<T>
    {
        private SupportedInfo<T> _info = new SupportedInfo<T>();
        private readonly HashSet<IPropagator> _neighbors = [];

        public SupportedInfo<T> Info => _info;

        public IEnumerable<T> CurrentValues =>
            _info.ConsistentValues(context.Enabled).Select(v => v.Value);

        public bool IsContradiction =>
            !_info.IsEmpty && !CurrentValues.Any();

        public void AddNeighbor(IPropagator propagator)
        {
            if (_neighbors.Add(propagator))
                scheduler.Enqueue(propagator);
        }

        public void AddInfo(IInfo<T> info)
        {
            var merged = _info.Merge(info);

            if (!ReferenceEquals(merged, _info))
            {
                _info = (SupportedInfo<T>)merged;
                foreach (var n in _neighbors)
                    scheduler.Enqueue(n);
            }
        }
        
        public void AddSupportedValue(
            T value,
            IEnumerable<Assumption> justification)
        {
            var updated = _info.Add(value, justification);
            if (!ReferenceEquals(updated, _info))
            {
                _info = updated;
                foreach (var n in _neighbors)
                    scheduler.Enqueue(n);
            }
        }
    }
}
