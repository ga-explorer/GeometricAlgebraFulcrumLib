namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class IntervalNotEqualPropagator : IPropagator
    {
        private readonly DependentCell<double> _a;
        private readonly DependentCell<double> _b;

        public IntervalNotEqualPropagator(
            Scheduler scheduler,
            DependentCell<double> a,
            DependentCell<double> b)
        {
            _a = a;
            _b = b;

            a.AddNeighbor(this);
            b.AddNeighbor(this);

            scheduler.Enqueue(this, priority: 1);
        }

        public void Run()
        {
            if (_a.Info is SupportedInterval ia &&
                _b.Info is SupportedInterval ib)
            {
                if (IsSingleton(ia, out var va))
                    Exclude(_b, va, ia.Lower.Justification);

                if (IsSingleton(ib, out var vb))
                    Exclude(_a, vb, ib.Lower.Justification);
            }
        }

        private static bool IsSingleton(SupportedInterval i, out double value)
        {
            if (i.Lower.Value == i.Upper.Value)
            {
                value = i.Lower.Value;
                return true;
            }

            value = 0;
            return false;
        }

        private static void Exclude(
            DependentCell<double> cell,
            double v,
            IEnumerable<Assumption> justification)
        {
            if (cell.Info is not SupportedInterval si)
                return;

            if (v == si.Lower.Value)
            {
                cell.AddInfo(new SupportedInterval(
                    new SupportedBound(v + 1, justification),
                    si.Upper));
            }
            else if (v == si.Upper.Value)
            {
                cell.AddInfo(new SupportedInterval(
                    si.Lower,
                    new SupportedBound(v - 1, justification)));
            }
        }
    }
}
