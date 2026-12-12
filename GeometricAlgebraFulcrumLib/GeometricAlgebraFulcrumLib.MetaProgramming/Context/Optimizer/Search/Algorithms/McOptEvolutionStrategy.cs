namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;

/// <summary>
/// A (mu + lambda) or (mu, lambda) evolution strategy. With the defaults (1 + 4) and
/// mutation only, this is the algorithm of the original
/// evolutionary optimizer that this framework replaced, rewritten over the generic interface.
/// </summary>
public sealed class McOptEvolutionStrategy : IMcOptMetaheuristic
{
    /// <summary>
    /// Number of parents kept each generation
    /// </summary>
    public int Mu { get; init; } = 1;

    /// <summary>
    /// Number of children created each generation
    /// </summary>
    public int Lambda { get; init; } = 4;

    /// <summary>
    /// True for (mu + lambda) selection (parents compete with children), false for (mu, lambda)
    /// </summary>
    public bool PlusSelection { get; init; } = true;

    /// <summary>
    /// Mutation strength passed to the problem (0 = one elementary move)
    /// </summary>
    public double MutationStrength { get; init; } = 0;

    /// <inheritdoc />
    public string Name
        => $"ES ({Mu}{(PlusSelection ? "+" : ",")}{Lambda})";


    /// <inheritdoc />
    public void Run<TState>(McOptSearchSession<TState> session)
    {
        var problem = session.Problem;
        var random = session.Random;

        var parents = new List<(TState State, double Cost)>
        {
            (session.InitialState, session.InitialCost)
        };

        while (parents.Count < Mu && !session.IsFinished)
        {
            var state = problem.CreateRandomState(random);
            parents.Add((state, session.Evaluate(state)));
        }

        while (!session.IsFinished)
        {
            var children = new List<(TState State, double Cost)>(Lambda);

            for (var i = 0; i < Lambda && !session.IsFinished; i++)
            {
                var parent = parents[random.Next(parents.Count)].State;
                var child = session.MutateToUnknown(parent, MutationStrength);

                children.Add((child, session.Evaluate(child)));
            }

            var pool = PlusSelection
                ? parents.Concat(children)
                : children.Count >= Mu ? children : parents.Concat(children);

            // On equal cost prefer the newest states (children), which allows neutral
            // drift across the plateaus typical of operation-count costs
            parents = pool
                .Select((p, index) => (p, index))
                .OrderBy(t => t.p.Cost)
                .ThenByDescending(t => t.index)
                .Take(Mu)
                .Select(t => t.p)
                .ToList();
        }
    }
}
