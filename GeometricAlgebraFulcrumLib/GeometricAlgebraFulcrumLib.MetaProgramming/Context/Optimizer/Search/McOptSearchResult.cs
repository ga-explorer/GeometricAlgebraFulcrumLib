namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// A point on the convergence curve: the best cost after a number of evaluations
/// </summary>
public sealed record McOptSearchHistoryPoint(
    int EvaluationCount,
    TimeSpan Elapsed,
    double BestCost
);

/// <summary>
/// The outcome of <see cref="McOptSearch.Run{TState}"/>
/// </summary>
/// <param name="ProblemName">The problem name</param>
/// <param name="MetaheuristicName">The metaheuristic name</param>
/// <param name="Seed">The random seed</param>
/// <param name="InitialState">The state the search started from</param>
/// <param name="InitialCost">Its cost</param>
/// <param name="BestState">The best state found</param>
/// <param name="BestCost">Its cost (never above <paramref name="InitialCost"/>)</param>
/// <param name="EvaluationCount">Distinct states evaluated</param>
/// <param name="CacheHitCount">Evaluation requests answered from the memo</param>
/// <param name="FailedEvaluationCount">Evaluations that threw (scored as infinite cost)</param>
/// <param name="Elapsed">Wall clock time</param>
/// <param name="StopReason">Which limit stopped the search</param>
/// <param name="History">The best cost each time it improved</param>
public sealed record McOptSearchResult<TState>(
    string ProblemName,
    string MetaheuristicName,
    int Seed,
    TState InitialState,
    double InitialCost,
    TState BestState,
    double BestCost,
    int EvaluationCount,
    int CacheHitCount,
    int FailedEvaluationCount,
    TimeSpan Elapsed,
    string StopReason,
    IReadOnlyList<McOptSearchHistoryPoint> History
)
{
    /// <summary>
    /// Cost reduction relative to the initial state
    /// </summary>
    public double Improvement
        => InitialCost - BestCost;

    /// <summary>
    /// A one-line summary of the run
    /// </summary>
    public override string ToString()
    {
        return $"{MetaheuristicName} on {ProblemName}: cost {InitialCost} -> {BestCost} in {EvaluationCount} evaluations ({CacheHitCount} memoized), {Elapsed.TotalSeconds:0.00} s, stopped by {StopReason}";
    }
}
