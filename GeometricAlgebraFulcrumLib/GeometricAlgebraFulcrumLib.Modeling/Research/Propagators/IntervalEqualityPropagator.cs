namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    /// <summary>
    /// Enforces interval equality between two cells.
    /// </summary>
    public sealed class IntervalEqualityPropagator : IPropagator
    {
        private readonly Cell<double> _x;
        private readonly Cell<double> _y;

        public IntervalEqualityPropagator(
            Scheduler scheduler,
            Cell<double> x,
            Cell<double> y)
        {
            _x = x;
            _y = y;

            x.AddNeighbor(this);
            y.AddNeighbor(this);

            scheduler.Enqueue(this, priority: 0);
        }

        public void Run()
        {
            if (_x.Info is Interval ix)
                _y.AddInfo(ix);

            if (_y.Info is Interval iy)
                _x.AddInfo(iy);
        }
    }
}