using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;

namespace GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Bezier.Optimizers;

public class PhCurveOptimizerPSO(
    int dim,
    Func<double[], PhBezierPolyCurve2D> map,
    PhOptimizerOptions opts,
    List<LinFloat64Vector2D> wps)
{
    public int SwarmSize { get; set; } = 100;
    
    public int MaxIter { get; set; } = 200;
    
    public double Inertia { get; set; } = 0.7;
    
    public double Cognitive { get; set; } = 1.4;
    
    public double Social { get; set; } = 1.4;
    
    public List<double[]> SeedGenomes { get; set; } = []; // NEW

    public bool EnableHybridInjection { get; set; } = false;
    
    public int InjectionCount { get; set; } = 5;
    
    public double InjectionStd { get; set; } = 0.05;


    private readonly Random _rng = new Random(0);


    public (double[] best, double bestF, PhBezierPolyCurve2D bestC) Run()
    {
        var n = SwarmSize;
        var pos = new double[n][];
        var vel = new double[n][];
        var pbest = new double[n][];
        var pbestF = new double[n];
        double[] gbest = null; 
        var gbestF = double.PositiveInfinity;

        // Insert seed genomes
        var idx = 0;
        foreach (var g in SeedGenomes)
        {
            if (idx < n)
            {
                pos[idx] = (double[])g.Clone();
                vel[idx] = new double[dim];
                
                pbest[idx] = (double[])pos[idx].Clone();
                pbestF[idx] = EvalFitness(pos[idx]);
                if (pbestF[idx] < gbestF)
                {
                    gbestF = pbestF[idx]; 
                    gbest = (double[])pbest[idx].Clone();
                }

                idx++;
            }
        }

        // Fill remainder with random
        for (; idx < n; idx++)
        {
            pos[idx] = new double[dim];
            vel[idx] = new double[dim];
            for (var d=0; d<dim; d++)
                pos[idx][d] = _rng.NextDouble()*2.0 - 1.0;
                
            pbest[idx] = (double[])pos[idx].Clone();
            pbestF[idx] = EvalFitness(pos[idx]);
            if (pbestF[idx] < gbestF)
            {
                gbestF = pbestF[idx]; 
                gbest = (double[])pbest[idx].Clone();
            }
        }
            
            
        for (var iter = 0; iter < MaxIter; iter++)
        {
            for (var i = 0; i < n; i++)
            {
                for (var d = 0; d < dim; d++)
                {
                    double r1 = _rng.NextDouble(), r2 = _rng.NextDouble();
                    vel[i][d] = Inertia * vel[i][d] + Cognitive * r1 * (pbest[i][d] - pos[i][d]) + Social * r2 * (gbest[d] - pos[i][d]);
                    pos[i][d] += vel[i][d];
                }
                var f = EvalFitness(pos[i]);
                if (f < pbestF[i])
                {
                    pbestF[i] = f; 
                    pbest[i] = (double[])pos[i].Clone();
                }

                if (f < gbestF)
                {
                    gbestF = f; 
                    gbest = (double[])pos[i].Clone();
                }

                if (EnableHybridInjection && gbest != null)
                {
                    var injected = HybridInjector.Inject(gbest, InjectionCount, InjectionStd);
                    foreach (var g in injected)
                    {
                        var replaceIdx = _rng.Next(n);
                        pos[replaceIdx] = g;
                        vel[replaceIdx] = new double[dim]; // reset velocity
                    }
                }
            }
        }

        

        var bestCurve = map(gbest);

        return (gbest, gbestF, bestCurve);
    }

    private double EvalFitness(double[] genome)
    {
        var curve = map(genome);
        var dev = PhOptimizerHelpers.WaypointProximityEnergy(curve, wps, opts);
        var (maxK, energy) = PhOptimizerHelpers.SampleCurvatureAndEnergy(curve, opts);
        var penalty = maxK > opts.KappaMax ? opts.CurvaturePenaltyWeight * (maxK - opts.KappaMax) : 0.0;
        return opts.WaypointWeight * dev + opts.EnergyWeight * energy + penalty + 1e-8 * GenomeNorm(genome);
    }

    private double GenomeNorm(double[] g) { double s = 0; foreach (var v in g) s += v * v; return Math.Sqrt(s); }
}