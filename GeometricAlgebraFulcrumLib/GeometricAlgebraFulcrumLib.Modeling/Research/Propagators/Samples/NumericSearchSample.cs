//namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

//public static class NumericSearchSample
//{
//    public static void Run()
//    {
//        var scheduler = new Scheduler();
//        var context = new AssumptionContext();
//        var backtracker = new BacktrackingEngine(context);

//        var x = new DependentCell<double>(scheduler, context);
//        var y = new DependentCell<double>(scheduler, context);
//        var product = new DependentCell<double>(scheduler, context);

//        x.AddInfo(new SupportedInterval(
//            new SupportedBound(1, Array.Empty<Assumption>()),
//            new SupportedBound(12, Array.Empty<Assumption>())));

//        y.AddInfo(new SupportedInterval(
//            new SupportedBound(1, Array.Empty<Assumption>()),
//            new SupportedBound(12, Array.Empty<Assumption>())));

//        product.AddInfo(new SupportedInterval(
//            new SupportedBound(12, Array.Empty<Assumption>()),
//            new SupportedBound(12, Array.Empty<Assumption>())));

//        new IntervalSplitPropagator(scheduler, x);
//        new IntervalSplitPropagator(scheduler, y);
//        new IntervalMultiplyPropagator(scheduler, x, y, product);

//        while (true)
//        {
//            scheduler.Run();

//            var contradiction = false;

//            foreach (var cell in new[] { x, y, product })
//            {
//                if (cell.Info is SupportedInterval si &&
//                    si.IsContradictory(out var c))
//                {
//                    if (!backtracker.Resolve(c))
//                        return;
//                    contradiction = true;
//                }
//            }

//            if (!contradiction)
//                break;
//        }

//        Console.WriteLine($"x ∈ {x.Info}");
//        Console.WriteLine($"y ∈ {y.Info}");
//    }
//}