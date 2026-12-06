// using Microsoft.Toolkit.HighPerformance;
//
// namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;
//
// public static class Sudoku4X4Sample
// {
//     public static void Run()
//     {
//         var scheduler = new Scheduler();
//         var context = new AssumptionContext();
//         var backtracker = new BacktrackingEngine(context);
//
//         var grid = new DependentCell<double>[4, 4];
//
//         for (var r = 0; r < 4; r++)
//         for (var c = 0; c < 4; c++)
//             grid[r, c] = new DependentCell<double>(scheduler, context);
//
//         // Initial puzzle
//         grid[0, 1].AddInfo(Fixed(3));
//         grid[1, 2].AddInfo(Fixed(4));
//         grid[2, 0].AddInfo(Fixed(1));
//         grid[3, 3].AddInfo(Fixed(2));
//
//         // Domain constraints
//         foreach (var cell in grid)
//             cell.AddInfo(new SupportedInterval(
//                 new SupportedBound(1, Array.Empty<Assumption>()),
//                 new SupportedBound(4, Array.Empty<Assumption>())));
//
//         // Row and column constraints
//         for (var i = 0; i < 4; i++)
//         {
//             AllDifferent(scheduler, grid.GetRow(i).ToArray());
//             AllDifferent(scheduler, grid.GetColumn(i).ToArray());
//         }
//
//         SolveWithBacktracking(scheduler, backtracker, grid);
//
//         Print(grid);
//     }
//
//     static SupportedInterval Fixed(double v)
//         => new(new SupportedBound(v, Array.Empty<Assumption>()),
//             new SupportedBound(v, Array.Empty<Assumption>()));
//
//     static void AllDifferent(Scheduler s, DependentCell<double>[] cells)
//     {
//         foreach (var a in cells)
//         foreach (var b in cells)
//             if (!ReferenceEquals(a, b))
//                 new IntervalNotEqualPropagator(s, a, b);
//     }
//
//     static void SolveWithBacktracking(
//         Scheduler scheduler,
//         BacktrackingEngine backtracker,
//         DependentCell<double>[,] grid)
//     {
//         while (true)
//         {
//             scheduler.Run();
//             foreach (var cell in grid)
//             {
//                 if (cell.Info is SupportedInterval si &&
//                     si.IsContradictory(out var c))
//                 {
//                     if (!backtracker.Resolve(c))
//                         return;
//                 }
//             }
//             break;
//         }
//     }
//
//     static void Print(DependentCell<double>[,] g)
//     {
//         for (var r = 0; r < 4; r++)
//         {
//             for (var c = 0; c < 4; c++)
//                 Console.Write($"{g[r, c].Info} ");
//             Console.WriteLine();
//         }
//     }
// }