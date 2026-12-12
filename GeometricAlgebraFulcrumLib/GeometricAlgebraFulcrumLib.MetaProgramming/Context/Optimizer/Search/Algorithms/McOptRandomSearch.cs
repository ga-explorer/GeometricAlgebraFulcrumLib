namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;

/// <summary>
/// Baseline: evaluate independent random states. Any useful metaheuristic should beat it.
/// </summary>
public sealed class McOptRandomSearch : IMcOptMetaheuristic
{
    public string Name
        => "Random search";

    public void Run<TState>(McOptSearchSession<TState> session)
    {
        while (!session.IsFinished)
            session.Evaluate(session.Problem.CreateRandomState(session.Random));
    }
}
