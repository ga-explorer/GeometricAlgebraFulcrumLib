namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class CosineIntervalPropagator : IPropagator
    {
        private readonly Cell<double> _angle;
        private readonly Cell<double> _cos;

        public CosineIntervalPropagator(
            Scheduler scheduler,
            Cell<double> angle,
            Cell<double> cos)
        {
            _angle = angle;
            _cos = cos;

            angle.AddNeighbor(this);
            scheduler.Enqueue(this, priority: 1);
        }

        public void Run()
        {
            if (_angle.Info is not Interval ia)
                return;

            var min = Math.Cos(ia.Max);
            var max = Math.Cos(ia.Min);

            _cos.AddInfo(new Interval(
                Math.Min(min, max),
                Math.Max(min, max)));
        }
    }
}
