namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class ProbabilisticInferenceSample
{
    public static void Run()
    {
        var scheduler = new Scheduler();
        var context = new AssumptionContext();

        var disease = new DependentCell<bool>(scheduler, context);
        var test = new DependentCell<bool>(scheduler, context);

        var dTrue = new WeightedAssumption("Disease", 0.01);
        var dFalse = new WeightedAssumption("NoDisease", 0.99);

        disease.AddSupportedValue(true, [dTrue]);
        disease.AddSupportedValue(false, [dFalse]);

        new ProbabilisticImplicationPropagator(
            scheduler,
            disease,
            test,
            pTrue: 0.9,
            pFalse: 0.2);

        scheduler.Run();

        Console.WriteLine($"Test outcome likelihoods: {test.Info}");
    }
}