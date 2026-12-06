namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class Kinematics2DSample
{
    public static void Run()
    {
        var scheduler = new Scheduler();

        var theta1 = new Cell<double>(scheduler);
        var theta2 = new Cell<double>(scheduler);
        var x = new Cell<double>(scheduler);
        var y = new Cell<double>(scheduler);

        theta1.AddInfo(new Interval(0, Math.PI));
        theta2.AddInfo(new Interval(0, Math.PI));

        var L1 = new Cell<double>(scheduler);
        var L2 = new Cell<double>(scheduler);

        L1.AddInfo(new Interval(1, 1));
        L2.AddInfo(new Interval(1, 1));

        // Approximate cos/sin bounds
        new CosineIntervalPropagator(scheduler, theta1, x);
        new SineIntervalPropagator(scheduler, theta1, y);

        x.AddInfo(new Interval(1.2, 1.4));
        y.AddInfo(new Interval(0.4, 0.6));

        scheduler.Run();

        Console.WriteLine($"θ1 ∈ {theta1}");
        Console.WriteLine($"θ2 ∈ {theta2}");
    }
}