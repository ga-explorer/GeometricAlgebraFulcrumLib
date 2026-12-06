namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    /// <summary>
    /// Exact-value information (simple case).
    /// </summary>
    public sealed class ExactValue<T> : IInfo<T>
        where T : IEquatable<T>
    {
        public static readonly ExactValue<T> Empty = new ExactValue<T>(default!, true);

        private readonly T _value;
        private readonly bool _isEmpty;

        private ExactValue(T value, bool isEmpty = false)
        {
            _value = value;
            _isEmpty = isEmpty;
        }

        public ExactValue(T value) : this(value, false) { }

        public bool IsEmpty => _isEmpty;
        public bool IsContradiction => false;

        public T Value
        {
            get
            {
                if (_isEmpty)
                    throw new InvalidOperationException("No value present.");
                return _value;
            }
        }

        public IInfo<T> Merge(IInfo<T> other)
        {
            if (other.IsEmpty)
                return this;

            if (other is ExactValue<T> ev)
            {
                if (_isEmpty)
                    return ev;

                if (_value.Equals(ev._value))
                    return this;

                throw new InvalidOperationException("Contradiction detected.");
            }

            throw new InvalidOperationException("Incompatible information types.");
        }

        public override string ToString()
            => IsEmpty ? "∅" : _value!.ToString();
    }
}
