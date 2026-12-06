namespace GeometricAlgebraFulcrumLib.Modeling.Research.CoupledOscillators;

public sealed class Soon1ClusteringEngine(
    List<Oscillator> oscillators,
    IPhaseFunction phaseFunction,
    ICouplingFunction coupling)
{
    public List<List<int>> Run(int maxIterations = 10000)
    {
        var n = oscillators.Count;

        for (var iter = 0; iter < maxIterations; iter++)
        {
            var firing = oscillators
                .OrderByDescending(o => o.Phase)
                .First();

            var delta = 1.0 - firing.Phase;

            foreach (var o in oscillators)
                o.Phase += delta;

            firing.Phase = 0.0;

            for (var j = 0; j < n; j++)
            {
                var o = oscillators[j];
                if (o.Id == firing.Id) continue;

                var x = phaseFunction.PhaseToState(o.Phase);
                x += coupling.Compute(firing.Id, o.Id);
                x = Math.Clamp(x, 0.0, 1.0);
                o.Phase = phaseFunction.StateToPhase(x);
            }

            // Reset synchronized oscillators
            foreach (var o in oscillators)
            {
                if (o.Phase >= 1.0)
                    o.Phase = 0.0;
            }
        }

        return ExtractClusters();
    }

    private List<List<int>> ExtractClusters(double tol = 1e-4)
    {
        var clusters = new List<List<int>>();

        foreach (var o in oscillators)
        {
            var cluster = clusters
                .FirstOrDefault(c =>
                    Synchronization.AreSynchronized(
                        oscillators[c[0]].Phase,
                        o.Phase,
                        tol));

            if (cluster == null)
            {
                clusters.Add([o.Id]);
            }
            else
            {
                cluster.Add(o.Id);
            }
        }

        return clusters;
    }
}