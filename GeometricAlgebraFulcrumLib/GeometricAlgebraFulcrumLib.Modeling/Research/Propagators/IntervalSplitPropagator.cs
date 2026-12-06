namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators;

public sealed class IntervalSplitPropagator : IPropagator
{
    private readonly DependentCell<double> _cell;
    private readonly Scheduler _scheduler;
    private bool _splitDone;

    public IntervalSplitPropagator(
        Scheduler scheduler,
        DependentCell<double> cell)
    {
        _scheduler = scheduler;
        _cell = cell;

        cell.AddNeighbor(this);
        scheduler.Enqueue(this, priority: 2);
    }

    public void Run()
    {
        if (_splitDone)
            return;

        if (_cell.Info is not SupportedInterval si)
            return;

        var mid = (si.Lower.Value + si.Upper.Value) / 2.0;

        var left = new ChoiceAssumption($"≤ {mid}");
        var right = new ChoiceAssumption($"≥ {mid}");

        var leftInterval = new SupportedInterval(
            new SupportedBound(
                si.Lower.Value,
                si.Lower.Justification.Append(left)),
            new SupportedBound(
                mid,
                si.Upper.Justification.Append(left)));

        var rightInterval = new SupportedInterval(
            new SupportedBound(
                mid,
                si.Lower.Justification.Append(right)),
            new SupportedBound(
                si.Upper.Value,
                si.Upper.Justification.Append(right)));

        _cell.AddInfo(leftInterval);
        _cell.AddInfo(rightInterval);

        _splitDone = true;
    }
}
