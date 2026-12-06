namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public static class BudgetAllocationSample
{
    public static void Run()
    {
        var scheduler = new Scheduler();

        var rent = new Cell<double>(scheduler);
        var food = new Cell<double>(scheduler);
        var total = new Cell<double>(scheduler);

        rent.AddInfo(new Interval(800, 1000));
        food.AddInfo(new Interval(300, 500));
        total.AddInfo(new Interval(1300, 1400));

        new IntervalAddPropagator(scheduler, rent, food, total);

        scheduler.Run();

        Console.WriteLine($"Rent ∈ {rent}");
        Console.WriteLine($"Food ∈ {food}");
    }
}