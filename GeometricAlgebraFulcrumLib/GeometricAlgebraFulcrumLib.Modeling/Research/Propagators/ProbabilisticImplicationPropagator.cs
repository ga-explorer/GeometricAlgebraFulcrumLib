
namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    public sealed class ProbabilisticImplicationPropagator : IPropagator
    {
        private readonly DependentCell<bool> _cause;
        private readonly DependentCell<bool> _effect;
        private readonly double _pTrue;
        private readonly double _pFalse;

        public ProbabilisticImplicationPropagator(
            Scheduler scheduler,
            DependentCell<bool> cause,
            DependentCell<bool> effect,
            double pTrue,
            double pFalse)
        {
            _cause = cause;
            _effect = effect;
            _pTrue = pTrue;
            _pFalse = pFalse;

            cause.AddNeighbor(this);
            scheduler.Enqueue(this, priority: 1);
        }

        public void Run()
        {
            foreach (var sv in _cause.Info.SupportedValues)
            {
                if (sv.Value)
                {
                    var a = new WeightedAssumption("P(effect|cause)", _pTrue);
                    _effect.AddSupportedValue(true, sv.Justification.Append(a));
                }
                else
                {
                    var a = new WeightedAssumption("P(effect|¬cause)", _pFalse);
                    _effect.AddSupportedValue(true, sv.Justification.Append(a));
                }
            }
        }
    }
}
