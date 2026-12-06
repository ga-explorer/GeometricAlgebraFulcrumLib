namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    /// <summary>
    /// Generic function propagator.
    /// </summary>
    public sealed class FunctionPropagator<T> : IPropagator
        where T : IEquatable<T>
    {
        private readonly Cell<T>[] _inputs;
        private readonly Cell<T> _output;
        private readonly Func<T[], T> _function;

        public FunctionPropagator(
            Scheduler scheduler,
            Func<T[], T> function,
            Cell<T> output,
            params Cell<T>[] inputs)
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
            foreach (var c in _inputs)
                if (c.Info.IsEmpty)
                    return;

            var values = new T[_inputs.Length];
            for (var i = 0; i < values.Length; i++)
                values[i] = ((ExactValue<T>)_inputs[i].Info).Value;

            var result = _function(values);
            _output.AddInfo(new ExactValue<T>(result));
        }
    }
}
