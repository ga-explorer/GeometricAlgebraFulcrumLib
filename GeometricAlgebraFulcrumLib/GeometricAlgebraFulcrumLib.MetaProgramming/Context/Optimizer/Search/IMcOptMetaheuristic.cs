namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// A search strategy that works on any <see cref="IMcOptSearchProblem{TState}"/>.
/// </summary>
/// <remarks>
/// An implementation only decides which states to evaluate next. It evaluates them
/// through <see cref="McOptSearchSession{TState}.Evaluate"/>, which memoizes costs,
/// enforces the budget, and tracks the best state, and it returns when
/// <see cref="McOptSearchSession{TState}.IsFinished"/> becomes true.
/// Use <see cref="McOptSearch.Run{TState}"/> to run a metaheuristic.
/// </remarks>
public interface IMcOptMetaheuristic
{
    /// <summary>
    /// A short name, including the main parameters, used in reports
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Search until <see cref="McOptSearchSession{TState}.IsFinished"/> is true. Start from
    /// <see cref="McOptSearchSession{TState}.InitialState"/> (already evaluated), create states
    /// with the problem's operators or <see cref="McOptSearchSession{TState}.MutateToUnknown"/>,
    /// and score them with <see cref="McOptSearchSession{TState}.Evaluate"/>. Use only
    /// <see cref="McOptSearchSession{TState}.Random"/> for randomness.
    /// </summary>
    void Run<TState>(McOptSearchSession<TState> session);
}
