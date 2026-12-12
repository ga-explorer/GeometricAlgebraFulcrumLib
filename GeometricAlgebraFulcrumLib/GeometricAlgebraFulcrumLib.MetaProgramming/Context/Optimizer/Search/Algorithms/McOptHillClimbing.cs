namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;

/// <summary>
/// Stochastic first-improvement hill climbing that accepts equal-cost moves; it
/// restarts from a perturbed copy of the best state after a run of rejected moves.
/// </summary>
public sealed class McOptHillClimbing : IMcOptMetaheuristic
{
    /// <summary>
    /// Consecutive rejected moves before restarting near the best state
    /// </summary>
    public int RestartAfterRejections { get; init; } = 50;

    /// <summary>
    /// Mutation strength of the restart perturbation
    /// </summary>
    public double RestartStrength { get; init; } = 0.1;

    /// <inheritdoc />
    public string Name
        => "Hill climbing";


    /// <inheritdoc />
    public void Run<TState>(McOptSearchSession<TState> session)
    {
        var problem = session.Problem;
        var random = session.Random;

        var current = session.InitialState;
        var currentCost = session.InitialCost;
        var rejections = 0;

        while (!session.IsFinished)
        {
            var candidate = session.MutateToUnknown(current, 0);
            var candidateCost = session.Evaluate(candidate);

            if (candidateCost <= currentCost)
            {
                current = candidate;
                currentCost = candidateCost;
                rejections = 0;
                continue;
            }

            if (++rejections < RestartAfterRejections)
                continue;

            current = problem.Mutate(session.BestState, random, RestartStrength);
            currentCost = session.Evaluate(current);
            rejections = 0;
        }
    }
}
