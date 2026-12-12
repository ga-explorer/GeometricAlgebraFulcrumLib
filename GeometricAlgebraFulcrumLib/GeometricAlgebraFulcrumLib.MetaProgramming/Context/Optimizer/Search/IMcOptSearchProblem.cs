namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search;

/// <summary>
/// A combinatorial optimization problem that a metaheuristic can search.
/// </summary>
/// <remarks>
/// The problem owns everything that depends on the representation: how states are
/// created, varied, recombined, identified and scored. Metaheuristics only see states
/// as opaque values, so the same algorithm can search any problem and a new problem
/// can be tried with every existing algorithm.
/// States must be treated as immutable: operators return new states.
/// </remarks>
/// <typeparam name="TState">The solution representation</typeparam>
public interface IMcOptSearchProblem<TState>
{
    /// <summary>
    /// A short name used in reports
    /// </summary>
    string Name { get; }

    /// <summary>
    /// The starting point of the search (normally the unchanged input)
    /// </summary>
    TState CreateInitialState();

    /// <summary>
    /// A random state, used by population based methods and random restarts
    /// </summary>
    TState CreateRandomState(Random random);

    /// <summary>
    /// Return a varied copy of a state. A strength of 0 asks for the smallest possible
    /// move (a neighbor); larger values in (0, 1] ask for proportionally larger jumps.
    /// The result must differ from the input whenever the problem allows it.
    /// </summary>
    TState Mutate(TState state, Random random, double strength);

    /// <summary>
    /// Combine two parents into one child
    /// </summary>
    TState Crossover(TState parent1, TState parent2, Random random);

    /// <summary>
    /// A canonical key; two states with the same key must have the same cost.
    /// Used to memoize evaluations.
    /// </summary>
    string GetStateKey(TState state);

    /// <summary>
    /// The cost to minimize. Return <see cref="double.PositiveInfinity"/> for
    /// infeasible states.
    /// </summary>
    double Evaluate(TState state);
}
