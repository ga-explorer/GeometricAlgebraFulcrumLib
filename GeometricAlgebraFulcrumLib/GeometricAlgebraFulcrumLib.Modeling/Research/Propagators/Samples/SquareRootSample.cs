namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class SquareRootSample
{
    public static void Run()
    {
        var scheduler = new Scheduler();

        var x = new Cell<double>(scheduler);
        var x2 = new Cell<double>(scheduler);

        x.AddInfo(new Interval(0, 2));
        x2.AddInfo(new Interval(2, 2));

        new IntervalMultiplyPropagator(scheduler, x, x, x2);

        scheduler.Run();

        Console.WriteLine($"√2 ∈ {x}");
    }
}