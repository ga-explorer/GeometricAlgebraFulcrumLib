namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class DependentFunctionPropagator<T> : IPropagator
        where T : IEquatable<T>
    {
        private readonly DependentCell<T>[] _inputs;
        private readonly DependentCell<T> _output;
        private readonly Func<T[], T> _function;

        public DependentFunctionPropagator(
            Scheduler scheduler,
            Func<T[], T> function,
            DependentCell<T> output,
            params DependentCell<T>[] inputs)
        {
            _function = function;
            _inputs = inputs;
            _output = output;

            foreach (var cell in inputs)
                cell.AddNeighbor(this);

            scheduler.Enqueue(this);
        }

        public void Run()
        {
            var valueSets = _inputs
                .Select(c => c.Info.SupportedValues)
                .ToArray();

            if (valueSets.Any(vs => !vs.Any()))
                return;

            foreach (var combination in Cartesian(valueSets))
            {
                var values = combination.Select(v => v.Value).ToArray();
                var assumptions = combination
                    .SelectMany(v => v.Justification)
                    .ToHashSet();

                var result = _function(values);
                _output.AddSupportedValue(result, assumptions);
            }
        }

        private static IEnumerable<List<SupportedValue<T>>> Cartesian(
            IEnumerable<SupportedValue<T>>[] sets)
        {
            IEnumerable<List<SupportedValue<T>>> acc =
                [[]];

            foreach (var set in sets)
            {
                acc = from prefix in acc
                    from item in set
                    select new List<SupportedValue<T>>(prefix) { item };
            }

            return acc;
        }
    }
}