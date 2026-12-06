namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    /// <summary>
    /// Dependency-tracked information: a set of supported values.
    /// </summary>
    public class SupportedInfo<T> : IInfo<T>
        where T : IEquatable<T>
    {
        private readonly List<SupportedValue<T>> _supported;

        public SupportedInfo()
        {
            _supported = [];
        }

        private SupportedInfo(IEnumerable<SupportedValue<T>> supported)
        {
            _supported = supported.ToList();
        }

        public bool IsEmpty => _supported.Count == 0;

        public bool IsContradiction => false; // determined externally via consistency

        public IEnumerable<SupportedValue<T>> SupportedValues => _supported;

        public SupportedInfo<T> Add(T value, IEnumerable<Assumption> justification)
        {
            var sv = new SupportedValue<T>(value, justification);
            return new SupportedInfo<T>(_supported.Concat([sv]));
        }

        /// <summary>
        /// Merge two supported-value sets.
        /// </summary>
        public IInfo<T> Merge(IInfo<T> other)
        {
            if (other is not SupportedInfo<T> o)
                throw new InvalidOperationException("Incompatible info types.");

            return new SupportedInfo<T>(_supported.Concat(o._supported));
        }

        /// <summary>
        /// Select all consistent supported values under enabled assumptions.
        /// </summary>
        public IEnumerable<SupportedValue<T>> ConsistentValues(
            HashSet<Assumption> enabledAssumptions)
        {
            return _supported.Where(sv =>
                sv.Justification.All(enabledAssumptions.Contains));
        }

        public override string ToString()
            => string.Join(" | ", _supported);
    }
}