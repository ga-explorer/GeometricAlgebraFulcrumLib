using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Genetic.Cost;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;
using GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Problems;

namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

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
    /// The recommended default metaheuristic
    /// </summary>
    public static IMcOptMetaheuristic DefaultMetaheuristic
        => new McOptEvolutionStrategy();

    /// <param name="context">
    /// An optimized context (see <see cref="MetaContext.OptimizeContext()"/>); it is not modified
    /// </param>
    public static McOptMergeSearchResult Run(
        MetaContext context,
        IMcOptMetaheuristic? metaheuristic = null,
        McOptSearchBudget? budget = null,
        int seed = 0,
        McGOptCostFunction? costFunction = null)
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
