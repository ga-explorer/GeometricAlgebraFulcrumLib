namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class TriangleGeometrySample
{
    public static void Run()
    {
        var scheduler = new Scheduler();

        var a = new Cell<double>(scheduler);
        var b = new Cell<double>(scheduler);
        var c = new Cell<double>(scheduler);

        a.AddInfo(new Interval(3, 5));
        b.AddInfo(new Interval(4, 6));

        new IntervalAddPropagator(scheduler, a, b, c);

        scheduler.Run();

        Console.WriteLine($"Side c ∈ {c}");
    }
}