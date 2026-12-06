namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class RectangleAreaSample
{
    public static void Run()
    {
        var scheduler = new Scheduler();

        var width = new Cell<double>(scheduler);
        var height = new Cell<double>(scheduler);
        var area = new Cell<double>(scheduler);

        area.AddInfo(new Interval(20, 30));
        width.AddInfo(new Interval(4, 10));

        new IntervalMultiplyPropagator(scheduler, width, height, area);

        scheduler.Run();

        Console.WriteLine($"Height ∈ {height}");
    }
}