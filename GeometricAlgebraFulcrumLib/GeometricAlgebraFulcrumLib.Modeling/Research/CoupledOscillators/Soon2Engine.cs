namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class Soon2Engine
{
    private readonly List<Oscillator> oscillators;
    private readonly List<double[]> data;
    private readonly List<Prototype> prototypes;
    private readonly IPhaseFunction phaseFunc;
    private readonly IDistanceMetric distance;
    private readonly IDifferentiableCoupling coupling;

    public Soon2Engine(
        List<double[]> data,
        List<Prototype> prototypes,
        IPhaseFunction phaseFunc,
        IDistanceMetric distance,
        IDifferentiableCoupling coupling,
        Random rng)
    {
        this.data = data;
        this.prototypes = prototypes;
        this.phaseFunc = phaseFunc;
        this.distance = distance;
        this.coupling = coupling;

        oscillators = data
            .Select((_, i) => new Oscillator(i, rng))
            .ToList();
    }

    public void Step(double lr)
    {
        var firing = oscillators.MaxBy(o => o.Phase)!;
        var i = firing.Id;

        var proto = prototypes
            .MinBy(p => distance.Distance(data[i], p.Center))!;

        var delta = 1.0 - firing.Phase;
        foreach (var o in oscillators) o.Phase += delta;
        firing.Phase = 0;

        var syncedSamples = new List<double[]>();

        foreach (var o in oscillators)
        {
            if (o.Id == i) continue;

            var d = distance.Distance(data[o.Id], proto.Center);
            var eps = coupling.Value(d);

            var x = phaseFunc.PhaseToState(o.Phase);
            x = Math.Clamp(x + eps, 0, 1);
            o.Phase = phaseFunc.StateToPhase(x);

            var synced = o.Phase >= 1.0;
            coupling.Update(d, synced, lr);

            if (synced)
            {
                o.Phase = 0;
                syncedSamples.Add(data[o.Id]);
            }
        }

        proto.Update(syncedSamples.Append(data[i]));
    }
}