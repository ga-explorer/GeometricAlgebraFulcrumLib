namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// A point on the convergence curve: the best cost after a number of evaluations
/// </summary>
public sealed record McOptSearchHistoryPoint(
    int EvaluationCount,
    TimeSpan Elapsed,
    double BestCost
);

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
    public double Improvement
        => InitialCost - BestCost;

    public override string ToString()
    {
        return $"{MetaheuristicName} on {ProblemName}: cost {InitialCost} -> {BestCost} in {EvaluationCount} evaluations ({CacheHitCount} memoized), {Elapsed.TotalSeconds:0.00} s, stopped by {StopReason}";
    }
}
