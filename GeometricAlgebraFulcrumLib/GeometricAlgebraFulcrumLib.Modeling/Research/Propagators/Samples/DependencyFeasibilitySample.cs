namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class DependencyFeasibilitySample
{
    public static void Run()
    {
        var scheduler = new Scheduler();
        var context = new AssumptionContext();

        var a = new Assumption("Assume low cost material");
        context.Enable(a);

        var strength = new DependentCell<double>(scheduler, context);

        strength.AddInfo(
            new SupportedInterval(
                new SupportedBound(50, [a]),
                new SupportedBound(100, [a])));

        strength.AddInfo(
            new SupportedInterval(
                new SupportedBound(120, []),
                new SupportedBound(200, [])));

        scheduler.Run();

        if (strength.Info is SupportedInterval si &&
            si.IsContradictory(out var contradiction))
        {
            Console.WriteLine(contradiction);
        }
    }
}