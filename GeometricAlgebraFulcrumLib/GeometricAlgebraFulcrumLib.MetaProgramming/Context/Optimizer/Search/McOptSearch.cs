namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// Runs a metaheuristic on a search problem
/// </summary>
public static class McOptSearch
{
    /// <summary>
    /// Search <paramref name="problem"/> with <paramref name="metaheuristic"/> until the budget is used
    /// </summary>
    /// <remarks>
    /// The initial state is evaluated first and is always part of the result, so the best
    /// cost is never worse than the initial cost. Runs are reproducible: the same seed,
    /// problem and metaheuristic give the same result (time budgets aside).
    /// </remarks>
    /// <param name="problem">What is searched</param>
    /// <param name="metaheuristic">How it is searched</param>
    /// <param name="budget">When to stop</param>
    /// <param name="seed">Seed of the random generator given to the metaheuristic</param>
    public static McOptSearchResult<TState> Run<TState>(
        IMcOptSearchProblem<TState> problem,
        IMcOptMetaheuristic metaheuristic,
        McOptSearchBudget budget,
        int seed = 0)
    {
        var session = new McOptSearchSession<TState>(problem, budget, new Random(seed));

        session.Start();

        if (!session.IsFinished)
            metaheuristic.Run(session);

        session.Stop();

        return new McOptSearchResult<TState>(
            problem.Name,
            metaheuristic.Name,
            seed,
            session.InitialState,
            session.InitialCost,
            session.BestState,
            session.BestCost,
            session.EvaluationCount,
            session.CacheHitCount,
            session.FailedEvaluationCount,
            session.Elapsed,
            session.StopReason,
            session.History
        );
    }
}
