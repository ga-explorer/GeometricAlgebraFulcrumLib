namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class SineIntervalPropagator : IPropagator
    {
        private readonly Cell<double> _angle;
        private readonly Cell<double> _sin;

        public SineIntervalPropagator(
            Scheduler scheduler,
            Cell<double> angle,
            Cell<double> sin)
        {
            _angle = angle;
            _sin = sin;

            angle.AddNeighbor(this);
            scheduler.Enqueue(this, priority: 1);
        }

        public void Run()
        {
            if (_angle.Info is not Interval ia)
                return;

            var min = Math.Sin(ia.Min);
            var max = Math.Sin(ia.Max);

            _sin.AddInfo(new Interval(
                Math.Min(min, max),
                Math.Max(min, max)));
        }
    }
}