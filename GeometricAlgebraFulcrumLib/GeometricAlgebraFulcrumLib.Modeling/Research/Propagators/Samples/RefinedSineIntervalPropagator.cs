namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public sealed class RefinedSineIntervalPropagator : IPropagator
{
    private readonly Cell<double> _angle;
    private readonly Cell<double> _sin;

    public RefinedSineIntervalPropagator(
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

        var values = new List<double>
        {
            Math.Sin(ia.Min),
            Math.Sin(ia.Max)
        };

        if (ia.Min <= Math.PI / 2 && ia.Max >= Math.PI / 2)
            values.Add(1);

        if (ia.Min <= 3 * Math.PI / 2 && ia.Max >= 3 * Math.PI / 2)
            values.Add(-1);

        _sin.AddInfo(new Interval(values.Min(), values.Max()));
    }
}