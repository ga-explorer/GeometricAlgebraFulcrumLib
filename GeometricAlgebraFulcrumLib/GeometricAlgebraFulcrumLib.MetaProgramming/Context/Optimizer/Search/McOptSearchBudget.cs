namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// Stopping rules of a search. The search stops as soon as any limit is reached.
/// </summary>
public sealed record McOptSearchBudget
{
    /// <summary>
    /// Maximum number of distinct states evaluated (memoized repeats are free)
    /// </summary>
    public int MaxEvaluations { get; init; } = 200;

    /// <summary>
    /// Maximum wall clock time
    /// </summary>
    public TimeSpan? MaxTime { get; init; }

    /// <summary>
    /// Stop when a state with a cost at or below this value is found
    /// </summary>
    public double? TargetCost { get; init; }

    /// <summary>
    /// Stop after this many distinct evaluations without improving the best cost
    /// </summary>
    public int? MaxEvaluationsWithoutImprovement { get; init; }

    /// <summary>
    /// Safety limit on evaluation requests (including memoized repeats), as a multiple
    /// of <see cref="MaxEvaluations"/>, so an algorithm that keeps revisiting known
    /// states still terminates
    /// </summary>
    public int MaxRequestsFactor { get; init; } = 20;


    /// <summary>
    /// A budget of <paramref name="maxEvaluations"/> distinct evaluations and no other limit
    /// </summary>
    public static McOptSearchBudget Evaluations(int maxEvaluations)
    {
        return new McOptSearchBudget { MaxEvaluations = maxEvaluations };
    }
}
