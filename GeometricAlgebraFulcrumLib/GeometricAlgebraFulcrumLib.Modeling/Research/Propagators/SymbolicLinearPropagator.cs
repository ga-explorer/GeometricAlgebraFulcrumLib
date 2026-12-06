namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class SymbolicLinearPropagator : IPropagator
    {
        private readonly int _a;
        private readonly int _b;
        private readonly Cell<string> _x;
        private readonly Cell<string> _y;

        public SymbolicLinearPropagator(
            Scheduler scheduler,
            int a,
            int b,
            Cell<string> x,
            Cell<string> y)
        {
            _a = a;
            _b = b;
            _x = x;
            _y = y;

            x.AddNeighbor(this);
            y.AddNeighbor(this);

            scheduler.Enqueue(this, priority: 0);
        }

        public void Run()
        {
            if (_y.Info is ExactValue<string> yv)
            {
                _x.AddInfo(new ExactValue<string>(
                    $"({yv.Value} - {_b}) / {_a}"));
            }

            if (_x.Info is ExactValue<string> xv)
            {
                _y.AddInfo(new ExactValue<string>(
                    $"{_a}*{xv.Value} + {_b}"));
            }
        }
    }
}