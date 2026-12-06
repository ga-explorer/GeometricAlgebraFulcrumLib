using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;

namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators.Samples;

public sealed class Sudoku9X9Solver
{
    private readonly Scheduler _scheduler = new Scheduler();
    private readonly AssumptionContext _context = new AssumptionContext();
    private readonly BacktrackingEngine _backtracker;
    private readonly DependentCell<double>[,] _grid = new DependentCell<double>[9, 9];

    public Sudoku9X9Solver()
    {
        _backtracker = new BacktrackingEngine(_context);

        for (var r = 0; r < 9; r++)
        for (var c = 0; c < 9; c++)
        {
            _grid[r, c] = new DependentCell<double>(_scheduler, _context);
            _grid[r, c].AddInfo(Domain(1, 9));
        }

        AddAllDifferentConstraints();
    }

    public void Set(int row, int col, int value)
    {
        _grid[row, col].AddInfo(Fixed(value));
    }

    public void Solve()
    {
        while (true)
        {
            _scheduler.Run();

            var contradiction = false;

            foreach (var cell in _grid)
            {
                if (cell.Info is SupportedInterval si &&
                    si.IsContradictory(out var c))
                {
                    if (!_backtracker.Resolve(c))
                        throw new InvalidOperationException("No solution");
                    contradiction = true;
                }
            }

            if (!contradiction && !NeedsSplit())
                break;

            SplitSmallestDomain();
        }
    }

    public void Print()
    {
        for (var r = 0; r < 9; r++)
        {
            for (var c = 0; c < 9; c++)
                Console.Write($"{_grid[r, c].Info} ");
            Console.WriteLine();
        }
    }

    /* ---------- helpers ---------- */

    private static SupportedInterval Domain(int a, int b) =>
        new SupportedInterval(new SupportedBound(a, []),
            new SupportedBound(b, []));

    private static SupportedInterval Fixed(int v) =>
        new SupportedInterval(new SupportedBound(v, []),
            new SupportedBound(v, []));

    private void AddAllDifferentConstraints()
    {
        for (var i = 0; i < 9; i++)
        {
            AllDifferent(Row(i));
            AllDifferent(Column(i));
        }

        for (var br = 0; br < 3; br++)
        for (var bc = 0; bc < 3; bc++)
            AllDifferent(Block(br, bc));
    }

    private void AllDifferent(IEnumerable<DependentCell<double>> cells)
    {
        var list = cells.ToList();
        for (var i = 0; i < list.Count; i++)
        for (var j = i + 1; j < list.Count; j++)
            new IntervalNotEqualPropagator(_scheduler, list[i], list[j]);
    }

    private IEnumerable<DependentCell<double>> Row(int r)
        => Enumerable.Range(0, 9).Select(c => _grid[r, c]);

    private IEnumerable<DependentCell<double>> Column(int c)
        => Enumerable.Range(0, 9).Select(r => _grid[r, c]);

    private IEnumerable<DependentCell<double>> Block(int br, int bc)
    {
        for (var r = br * 3; r < br * 3 + 3; r++)
        for (var c = bc * 3; c < bc * 3 + 3; c++)
            yield return _grid[r, c];
    }

    private bool NeedsSplit()
        => _grid.GetItems().Any(c => c.Info is SupportedInterval si &&
                          si.Upper.Value - si.Lower.Value > 0);

    private void SplitSmallestDomain()
    {
        var cell = _grid.GetItems()
            .Select(c => (Cell: c, Interval: (SupportedInterval)c.Info))
            .Where(x => x.Interval.Upper.Value > x.Interval.Lower.Value)
            .OrderBy(x => x.Interval.Upper.Value - x.Interval.Lower.Value)
            .First().Cell;

        new IntervalSplitPropagator(_scheduler, cell);
    }
}