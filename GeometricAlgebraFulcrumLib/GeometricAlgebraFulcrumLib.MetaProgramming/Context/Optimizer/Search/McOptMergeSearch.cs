using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Problems;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// The result of <see cref="McOptMergeSearch.Run"/>
/// </summary>
/// <param name="Search">Search statistics, the best state and its cost</param>
/// <param name="BestContext">The decoded best context (a new context; the input is not modified)</param>
public sealed record McOptMergeSearchResult(
    McOptSearchResult<McOptBitVector> Search,
    MetaContext BestContext
);

/// <summary>
/// Search-based post optimization of a context: run any metaheuristic on a
/// <see cref="McOptMergeSelectionProblem"/> and return the best decoded context.
/// </summary>
public static class McOptMergeSearch
{
    /// <summary>
    /// The default metaheuristic: a (1 + 4) evolution strategy, the most consistent
    /// method in the benchmarks
    /// </summary>
    public static IMcOptMetaheuristic DefaultMetaheuristic
        => new McOptEvolutionStrategy();

    /// <summary>
    /// Search for a cheaper version of an optimized context by dissolving
    /// intermediate variables (see <see cref="McOptMergeSelectionProblem"/>)
    /// </summary>
    /// <param name="context">
    /// An optimized context (see <see cref="MetaContext.OptimizeContext()"/>); it is not modified
    /// </param>
    /// <param name="metaheuristic">Defaults to <see cref="DefaultMetaheuristic"/></param>
    /// <param name="budget">Defaults to 200 distinct evaluations</param>
    /// <param name="seed">Random seed, for reproducible runs</param>
    /// <param name="costFunction">Defaults to <see cref="McOptCostFunction.ComputationsCount"/></param>
    /// <returns>
    /// The search statistics and the decoded best context. The best context is a new
    /// context even when no improvement was found.
    /// </returns>
    public static McOptMergeSearchResult Run(
        MetaContext context,
        IMcOptMetaheuristic? metaheuristic = null,
        McOptSearchBudget? budget = null,
        int seed = 0,
        McOptCostFunction? costFunction = null)
    {
        var problem = new McOptMergeSelectionProblem(context, costFunction);

        var result = McOptSearch.Run(
            problem,
            metaheuristic ?? DefaultMetaheuristic,
            budget ?? new McOptSearchBudget(),
            seed
        );

        var bestContext = problem.Decode(result.BestState);

        return new McOptMergeSearchResult(result, bestContext);
    }
}
