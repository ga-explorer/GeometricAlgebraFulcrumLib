namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class IntervalAddPropagator : IPropagator
    {
        private readonly Cell<double> _a, _b, _sum;

        public IntervalAddPropagator(
            Scheduler scheduler,
            Cell<double> a,
            Cell<double> b,
            Cell<double> sum)
        {
            _a = a; _b = b; _sum = sum;

            a.AddNeighbor(this);
            b.AddNeighbor(this);
            sum.AddNeighbor(this);

            scheduler.Enqueue(this, priority: 1);
        }

        public void Run()
        {
            if (_a.Info is not Interval ia ||
                _b.Info is not Interval ib ||
                _sum.Info is not Interval isv)
                return;

            _sum.AddInfo(new Interval(
                ia.Min + ib.Min,
                ia.Max + ib.Max));

            _a.AddInfo(new Interval(
                isv.Min - ib.Max,
                isv.Max - ib.Min));

            _b.AddInfo(new Interval(
                isv.Min - ia.Max,
                isv.Max - ia.Min));
        }
    }
}