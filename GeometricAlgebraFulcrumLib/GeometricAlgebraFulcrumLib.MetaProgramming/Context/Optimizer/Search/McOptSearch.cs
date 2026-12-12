namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// Runs a metaheuristic on a search problem
/// </summary>
public static class McOptSearch
{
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
