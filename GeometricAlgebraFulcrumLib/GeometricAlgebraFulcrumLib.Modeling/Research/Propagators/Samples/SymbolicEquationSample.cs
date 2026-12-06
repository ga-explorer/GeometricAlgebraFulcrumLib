namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class SymbolicEquationSample
{
    public static void Run()
    {
        var scheduler = new Scheduler();

        var x = new Cell<string>(scheduler);
        var y = new Cell<string>(scheduler);

        y.AddInfo(new ExactValue<string>("11"));

        new SymbolicLinearPropagator(
            scheduler,
            a: 2,
            b: 3,
            x,
            y);

        scheduler.Run();

        Console.WriteLine($"x = {x}");
    }
}