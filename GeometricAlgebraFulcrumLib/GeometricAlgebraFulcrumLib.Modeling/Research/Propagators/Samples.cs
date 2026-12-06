
namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators;

public static class ExampleSamples
{
    public static void Example1()
    {
        var scheduler = new Scheduler();

        var f = new Cell<double>(scheduler);
        var c = new Cell<double>(scheduler);

        var thirtyTwo = new Cell<double>(scheduler);
        var five = new Cell<double>(scheduler);
        var nine = new Cell<double>(scheduler);

        thirtyTwo.AddInfo(new ExactValue<double>(32));
        five.AddInfo(new ExactValue<double>(5));
        nine.AddInfo(new ExactValue<double>(9));

        var fMinus32 = new Cell<double>(scheduler);
        var times5 = new Cell<double>(scheduler);

        new FunctionPropagator<double>(scheduler, xs => xs[0] - xs[1], fMinus32, f, thirtyTwo);
        new FunctionPropagator<double>(scheduler, xs => xs[0] * xs[1], times5, fMinus32, five);
        new FunctionPropagator<double>(scheduler, xs => xs[0] / xs[1], c, times5, nine);

        f.AddInfo(new ExactValue<double>(77));

        scheduler.Run();

        Console.WriteLine($"Celsius = {c}");
    }

    public static void Example2()
    {
        var scheduler = new Scheduler();

        var F = new Cell<double>(scheduler);
        var C = new Cell<double>(scheduler);

        F.AddInfo(new Interval(68, 86));

        var affine = new AffineTemplate(
            scheduler,
            F,
            a: 5.0 / 9.0,
            b: -160.0 / 9.0);

        new IntervalEqualityPropagator(scheduler, affine.Y, C);

        scheduler.Run();

        Console.WriteLine(C); // [20, 30]

    }
}