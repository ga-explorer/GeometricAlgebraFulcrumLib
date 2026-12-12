namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;

/// <summary>
/// Late acceptance hill climbing (Burke and Bykov): a candidate is accepted if it is
/// no worse than the current state or than the current state L steps ago. It has a
/// single, scale-free parameter (the history length), which makes it robust for
/// integer costs such as operation counts.
/// </summary>
public sealed class McOptLateAcceptanceHillClimbing : IMcOptMetaheuristic
{
    /// <summary>
    /// The history length L: how many steps back a candidate is compared
    /// </summary>
    public int HistoryLength { get; init; } = 20;

    /// <summary>
    /// Mutation strength passed to the problem (0 = one elementary move)
    /// </summary>
    public double MutationStrength { get; init; } = 0;

    /// <inheritdoc />
    public string Name
        => $"LAHC (L = {HistoryLength})";


    /// <inheritdoc />
    public void Run<TState>(McOptSearchSession<TState> session)
    {
        var problem = session.Problem;
        var random = session.Random;

        var current = session.InitialState;
        var currentCost = session.InitialCost;

        var history = Enumerable.Repeat(currentCost, HistoryLength).ToArray();
        var step = 0;

        while (!session.IsFinished)
        {
            var candidate = session.MutateToUnknown(current, MutationStrength);
            var candidateCost = session.Evaluate(candidate);

            var v = step % HistoryLength;

            if (candidateCost <= history[v] || candidateCost <= currentCost)
            {
                current = candidate;
                currentCost = candidateCost;
            }

            if (currentCost < history[v])
                history[v] = currentCost;

            step++;
        }
    }
}
