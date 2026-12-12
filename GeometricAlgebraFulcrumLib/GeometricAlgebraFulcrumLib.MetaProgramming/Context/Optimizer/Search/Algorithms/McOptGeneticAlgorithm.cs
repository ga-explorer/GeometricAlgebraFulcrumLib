namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;

/// <summary>
/// A generational genetic algorithm with tournament selection, the problem's crossover
/// and mutation operators, and elitism.
/// </summary>
public sealed class McOptGeneticAlgorithm : IMcOptMetaheuristic
{
    /// <summary>
    /// Number of individuals per generation
    /// </summary>
    public int PopulationSize { get; init; } = 16;

    /// <summary>
    /// Individuals compared in each tournament selection
    /// </summary>
    public int TournamentSize { get; init; } = 2;

    /// <summary>
    /// Probability that a child is produced by crossover rather than copied from one parent
    /// </summary>
    public double CrossoverRate { get; init; } = 0.8;

    /// <summary>
    /// Probability that a child is mutated (children identical to known states are always mutated)
    /// </summary>
    public double MutationRate { get; init; } = 1;

    /// <summary>
    /// Mutation strength passed to the problem (0 = one elementary move)
    /// </summary>
    public double MutationStrength { get; init; } = 0;

    /// <summary>
    /// Best individuals copied unchanged into the next generation
    /// </summary>
    public int EliteCount { get; init; } = 2;

    /// <inheritdoc />
    public string Name
        => $"GA (pop {PopulationSize}, tournament {TournamentSize})";


    /// <inheritdoc />
    public void Run<TState>(McOptSearchSession<TState> session)
    {
        var problem = session.Problem;
        var random = session.Random;

        var population = new List<(TState State, double Cost)>(PopulationSize)
        {
            (session.InitialState, session.InitialCost)
        };

        // Seed half of the population around the initial state, half at random
        while (population.Count < PopulationSize && !session.IsFinished)
        {
            var state = population.Count % 2 == 0
                ? problem.CreateRandomState(random)
                : problem.Mutate(session.InitialState, random, MutationStrength);

            population.Add((state, session.Evaluate(state)));
        }

        while (!session.IsFinished)
        {
            var next = population
                .OrderBy(p => p.Cost)
                .Take(Math.Min(EliteCount, population.Count))
                .ToList();

            while (next.Count < PopulationSize && !session.IsFinished)
            {
                var parent1 = Tournament(population, random);

                var child = random.NextDouble() < CrossoverRate
                    ? problem.Crossover(parent1, Tournament(population, random), random)
                    : parent1;

                if (random.NextDouble() < MutationRate || session.IsKnown(child))
                    child = session.MutateToUnknown(child, MutationStrength);

                next.Add((child, session.Evaluate(child)));
            }

            population = next;
        }
    }

    /// <summary>
    /// The best of <see cref="TournamentSize"/> random individuals
    /// </summary>
    private TState Tournament<TState>(List<(TState State, double Cost)> population, Random random)
    {
        var best = population[random.Next(population.Count)];

        for (var i = 1; i < TournamentSize; i++)
        {
            var other = population[random.Next(population.Count)];

            if (other.Cost < best.Cost)
                best = other;
        }

        return best.State;
    }
}
