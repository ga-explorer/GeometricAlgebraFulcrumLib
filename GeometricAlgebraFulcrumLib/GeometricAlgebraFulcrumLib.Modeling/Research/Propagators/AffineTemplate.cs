namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class AffineTemplate : NetworkTemplate
    {
        public Cell<double> X { get; }
        public Cell<double> Y { get; }

        public AffineTemplate(
            Scheduler scheduler,
            Cell<double> x,
            double a,
            double b)
            : base(scheduler)
        {
            X = x;
            Y = new Cell<double>(scheduler);

            var A = new Cell<double>(scheduler);
            var B = new Cell<double>(scheduler);

            A.AddInfo(new Interval(a, a));
            B.AddInfo(new Interval(b, b));

            var ax = new Cell<double>(scheduler);

            new IntervalMultiplyPropagator(scheduler, A, X, ax);
            new IntervalAddPropagator(scheduler, ax, B, Y);
        }
    }
}
