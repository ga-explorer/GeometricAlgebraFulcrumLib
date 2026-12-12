namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;

/// <summary>
/// A generational genetic algorithm with tournament selection, the problem's crossover
/// and mutation operators, and elitism.
/// </summary>
public sealed class McOptGeneticAlgorithm : IMcOptMetaheuristic
{
    public int PopulationSize { get; init; } = 16;

    public int TournamentSize { get; init; } = 2;

    public double CrossoverRate { get; init; } = 0.8;

    public double MutationRate { get; init; } = 1;

    public double MutationStrength { get; init; } = 0;

    public int EliteCount { get; init; } = 2;

    public string Name
        => $"GA (pop {PopulationSize}, tournament {TournamentSize})";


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
