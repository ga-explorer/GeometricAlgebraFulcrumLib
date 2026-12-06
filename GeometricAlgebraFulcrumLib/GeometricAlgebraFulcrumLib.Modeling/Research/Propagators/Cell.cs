namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    /// <summary>
    /// A cell accumulates information and notifies propagators.
    /// </summary>
    public sealed class Cell<T>(Scheduler scheduler)
        where T : IEquatable<T>
    {
        private IInfo<T> _info = ExactValue<T>.Empty;
        private readonly HashSet<IPropagator> _neighbors = [];

        public IInfo<T> Info => _info;

        public void AddNeighbor(IPropagator propagator)
        {
            if (_neighbors.Add(propagator))
                scheduler.Enqueue(propagator);
        }

        public void AddInfo(IInfo<T> increment)
        {
            var merged = _info.Merge(increment);

            if (!ReferenceEquals(merged, _info))
            {
                _info = merged;
                foreach (var n in _neighbors)
                    scheduler.Enqueue(n);
            }
        }

        public override string ToString() => _info.ToString();
    }
}
