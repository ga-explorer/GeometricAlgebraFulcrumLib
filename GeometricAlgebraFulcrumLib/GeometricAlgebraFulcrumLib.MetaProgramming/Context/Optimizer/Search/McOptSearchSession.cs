using System.Diagnostics;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// The state of one search run, shared between <see cref="McOptSearch"/> and a
/// metaheuristic: memoized evaluation, budget accounting, best-so-far tracking and
/// the convergence history.
/// </summary>
public sealed class McOptSearchSession<TState>
{
    private readonly Dictionary<string, double> _costCache
        = new Dictionary<string, double>();

    private readonly List<McOptSearchHistoryPoint> _history
        = new List<McOptSearchHistoryPoint>();

    private readonly Stopwatch _stopwatch = new Stopwatch();

    private int _requestCount;
    private int _lastImprovementEvaluation;


    /// <summary>
    /// The problem being searched; use its operators to create new states
    /// </summary>
    public IMcOptSearchProblem<TState> Problem { get; }

    /// <summary>
    /// The stopping rules
    /// </summary>
    public McOptSearchBudget Budget { get; }

    /// <summary>
    /// The seeded random generator; use only this one, so runs are reproducible
    /// </summary>
    public Random Random { get; }

    /// <summary>
    /// The problem's initial state, evaluated before the metaheuristic starts
    /// </summary>
    public TState InitialState { get; private set; } = default!;

    /// <summary>
    /// The cost of <see cref="InitialState"/>
    /// </summary>
    public double InitialCost { get; private set; } = double.PositiveInfinity;

    /// <summary>
    /// The best state evaluated so far
    /// </summary>
    public TState BestState { get; private set; } = default!;

    /// <summary>
    /// The cost of <see cref="BestState"/>
    /// </summary>
    public double BestCost { get; private set; } = double.PositiveInfinity;

    /// <summary>
    /// Number of distinct states evaluated by the problem
    /// </summary>
    public int EvaluationCount { get; private set; }

    /// <summary>
    /// Number of evaluation requests answered from the memo
    /// </summary>
    public int CacheHitCount { get; private set; }

    /// <summary>
    /// Number of evaluations that threw an exception (scored as infinite cost)
    /// </summary>
    public int FailedEvaluationCount { get; private set; }

    /// <summary>
    /// Time since the search started
    /// </summary>
    public TimeSpan Elapsed
        => _stopwatch.Elapsed;

    /// <summary>
    /// The best cost each time it improved (the convergence curve)
    /// </summary>
    public IReadOnlyList<McOptSearchHistoryPoint> History
        => _history;

    /// <summary>
    /// Which limit stopped the search; empty while it runs
    /// </summary>
    public string StopReason { get; private set; } = string.Empty;

    /// <summary>
    /// True once any budget limit is reached; metaheuristics must return when this is true
    /// </summary>
    public bool IsFinished
    {
        get
        {
            if (StopReason.Length > 0) return true;

            if (EvaluationCount >= Budget.MaxEvaluations)
                StopReason = "evaluation budget";
            else if (Budget.MaxTime is { } maxTime && _stopwatch.Elapsed >= maxTime)
                StopReason = "time budget";
            else if (Budget.TargetCost is { } target && BestCost <= target)
                StopReason = "target cost";
            else if (Budget.MaxEvaluationsWithoutImprovement is { } stagnation &&
                     EvaluationCount - _lastImprovementEvaluation >= stagnation)
                StopReason = "stagnation";
            else if (_requestCount >= (long)Budget.MaxEvaluations * Budget.MaxRequestsFactor)
                StopReason = "request limit";

            return StopReason.Length > 0;
        }
    }

    /// <summary>
    /// Fraction of the budget used so far, in [0, 1]; useful for schedules such as
    /// simulated annealing cooling
    /// </summary>
    public double Progress
    {
        get
        {
            var progress = (double)EvaluationCount / Budget.MaxEvaluations;

            if (Budget.MaxTime is { } maxTime && maxTime > TimeSpan.Zero)
                progress = Math.Max(progress, _stopwatch.Elapsed / maxTime);

            return Math.Clamp(progress, 0d, 1d);
        }
    }


    /// <summary>
    /// Created by <see cref="McOptSearch.Run{TState}"/>
    /// </summary>
    internal McOptSearchSession(IMcOptSearchProblem<TState> problem, McOptSearchBudget budget, Random random)
    {
        if (budget.MaxEvaluations < 1)
            throw new ArgumentOutOfRangeException(nameof(budget));

        Problem = problem;
        Budget = budget;
        Random = random;
    }


    /// <summary>
    /// Start the clock and evaluate the initial state
    /// </summary>
    internal void Start()
    {
        _stopwatch.Start();

        InitialState = Problem.CreateInitialState();
        InitialCost = Evaluate(InitialState);
    }

    /// <summary>
    /// Stop the clock and set <see cref="StopReason"/>
    /// </summary>
    internal void Stop()
    {
        _stopwatch.Stop();

        if (!IsFinished)
            StopReason = "algorithm finished";
    }

    /// <summary>
    /// The cost of a state. Repeated states are answered from a memo without using
    /// the budget. Once the budget is exhausted, states that were not evaluated before
    /// get <see cref="double.PositiveInfinity"/>.
    /// </summary>
    public double Evaluate(TState state)
    {
        _requestCount++;

        var key = Problem.GetStateKey(state);

        if (_costCache.TryGetValue(key, out var cost))
        {
            CacheHitCount++;
            return cost;
        }

        if (EvaluationCount > 0 && IsFinished)
            return double.PositiveInfinity;

        try
        {
            cost = Problem.Evaluate(state);
        }
        catch (Exception)
        {
            FailedEvaluationCount++;
            cost = double.PositiveInfinity;
        }

        if (double.IsNaN(cost))
            cost = double.PositiveInfinity;

        _costCache[key] = cost;
        EvaluationCount++;

        if (cost < BestCost || EvaluationCount == 1)
        {
            if (cost < BestCost)
                _lastImprovementEvaluation = EvaluationCount;

            BestCost = cost;
            BestState = state;

            _history.Add(new McOptSearchHistoryPoint(EvaluationCount, _stopwatch.Elapsed, cost));
        }

        return cost;
    }

    /// <summary>
    /// Mutate a state, preferring states that were not evaluated yet. After a few
    /// attempts that only produce known states (for example around a local optimum
    /// whose neighbors were all visited) the mutation strength is raised step by step,
    /// so local search methods escape instead of spinning on memoized states.
    /// </summary>
    public TState MutateToUnknown(TState state, double strength = 0, int attemptsPerStrength = 8)
    {
        var candidate = state;

        while (true)
        {
            for (var i = 0; i < attemptsPerStrength; i++)
            {
                candidate = Problem.Mutate(state, Random, strength);

                if (!IsKnown(candidate))
                    return candidate;
            }

            if (strength >= 1)
                return candidate;

            strength = Math.Min(1, Math.Max(0.05, 2 * strength));
        }
    }

    /// <summary>
    /// True if the state was already evaluated
    /// </summary>
    public bool IsKnown(TState state)
    {
        return _costCache.ContainsKey(Problem.GetStateKey(state));
    }
}
