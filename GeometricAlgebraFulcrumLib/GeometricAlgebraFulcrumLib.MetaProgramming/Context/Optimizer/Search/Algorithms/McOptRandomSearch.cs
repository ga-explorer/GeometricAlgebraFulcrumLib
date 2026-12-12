namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;

/// <summary>
/// Baseline: evaluate independent random states. Any useful metaheuristic should beat it.
/// </summary>
public sealed class McOptRandomSearch : IMcOptMetaheuristic
{
    /// <inheritdoc />
    public string Name
        => "Random search";

    /// <inheritdoc />
    public void Run<TState>(McOptSearchSession<TState> session)
    {
        while (!session.IsFinished)
            session.Evaluate(session.Problem.CreateRandomState(session.Random));
    }
}
