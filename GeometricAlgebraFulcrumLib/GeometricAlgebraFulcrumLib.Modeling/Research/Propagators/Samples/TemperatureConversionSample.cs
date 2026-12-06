namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class TemperatureConversionSample
{
    public static void Run()
    {
        var scheduler = new Scheduler();

        var F = new Cell<double>(scheduler);
        var C = new Cell<double>(scheduler);

        var affine = new AffineTemplate(
            scheduler,
            F,
            a: 5.0 / 9.0,
            b: -160.0 / 9.0);

        new IntervalEqualityPropagator(scheduler, affine.Y, C);

        C.AddInfo(new Interval(20, 30));

        scheduler.Run();

        Console.WriteLine($"F ∈ {F}");
    }
}