namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    /// <summary>
    /// Bidirectional interval multiplication propagator:
    /// a * b = product
    /// </summary>
    public sealed class IntervalMultiplyPropagator : IPropagator
    {
        private readonly Cell<double> _a;
        private readonly Cell<double> _b;
        private readonly Cell<double> _product;

        public IntervalMultiplyPropagator(
            Scheduler scheduler,
            Cell<double> a,
            Cell<double> b,
            Cell<double> product)
        {
            _a = a;
            _b = b;
            _product = product;

            a.AddNeighbor(this);
            b.AddNeighbor(this);
            product.AddNeighbor(this);

            scheduler.Enqueue(this, priority: 1);
        }

        public void Run()
        {
            if (_a.Info is not Interval ia ||
                _b.Info is not Interval ib ||
                _product.Info is not Interval ip)
                return;

            // Forward: a * b -> product
            var pCandidates = new[]
            {
                ia.Min * ib.Min,
                ia.Min * ib.Max,
                ia.Max * ib.Min,
                ia.Max * ib.Max
            };

            _product.AddInfo(new Interval(
                Min(pCandidates),
                Max(pCandidates)));

            // Backward: product / b -> a
            if (!CrossesZero(ib))
            {
                var aCandidates = new[]
                {
                    ip.Min / ib.Min,
                    ip.Min / ib.Max,
                    ip.Max / ib.Min,
                    ip.Max / ib.Max
                };

                _a.AddInfo(new Interval(
                    Min(aCandidates),
                    Max(aCandidates)));
            }

            // Backward: product / a -> b
            if (!CrossesZero(ia))
            {
                var bCandidates = new[]
                {
                    ip.Min / ia.Min,
                    ip.Min / ia.Max,
                    ip.Max / ia.Min,
                    ip.Max / ia.Max
                };

                _b.AddInfo(new Interval(
                    Min(bCandidates),
                    Max(bCandidates)));
            }
        }

        private static bool CrossesZero(Interval i)
            => i.Min <= 0 && i.Max >= 0;

        private static double Min(double[] xs)
        {
            var m = xs[0];
            foreach (var x in xs)
                m = Math.Min(m, x);
            return m;
        }

        private static double Max(double[] xs)
        {
            var m = xs[0];
            foreach (var x in xs)
                m = Math.Max(m, x);
            return m;
        }
    }
}
