namespace GeometricAlgebraFulcrumLib.MetaProgramming.Context.Optimizer.Search.Algorithms;

/// <summary>
/// Simulated annealing with an automatically calibrated start temperature and a
/// geometric schedule driven by the fraction of the budget used, so it adapts to both
/// evaluation and time budgets. Equal-cost moves are always accepted, which lets the
/// search drift across the large plateaus typical of operation-count costs.
/// </summary>
public sealed class McOptSimulatedAnnealing : IMcOptMetaheuristic
{
    /// <summary>
    /// Probability of accepting an average uphill move at the start
    /// </summary>
    public double InitialAcceptance { get; init; } = 0.5;

    /// <summary>
    /// Final temperature as a fraction of the initial one
    /// </summary>
    public double FinalTemperatureRatio { get; init; } = 1e-3;

    /// <summary>
    /// Number of neighbors sampled to calibrate the start temperature
    /// </summary>
    public int CalibrationSamples { get; init; } = 10;

    /// <summary>
    /// Return to the best state after this many moves without improving it (0 disables)
    /// </summary>
    public int RestartAfterMoves { get; init; } = 100;

    /// <summary>
    /// Mutation strength passed to the problem (0 = one elementary move)
    /// </summary>
    public double MutationStrength { get; init; } = 0;

    /// <inheritdoc />
    public string Name
        => "Simulated annealing";


    /// <inheritdoc />
    public void Run<TState>(McOptSearchSession<TState> session)
    {
        var problem = session.Problem;
        var random = session.Random;

        var current = session.InitialState;
        var currentCost = session.InitialCost;

        // Calibration: mean uphill delta among a few neighbors of the start
        var upDeltas = new List<double>();
        for (var i = 0; i < CalibrationSamples && !session.IsFinished; i++)
        {
            var neighbor = problem.Mutate(current, random, MutationStrength);
            var cost = session.Evaluate(neighbor);

            if (double.IsFinite(cost) && cost > currentCost)
                upDeltas.Add(cost - currentCost);
        }

        var meanUp = upDeltas.Count > 0 ? upDeltas.Average() : 1d;
        var t0 = -meanUp / Math.Log(InitialAcceptance);

        // Calibration samples may already contain improvements
        current = session.BestState;
        currentCost = session.BestCost;

        var movesSinceBest = 0;
        var bestCost = session.BestCost;

        while (!session.IsFinished)
        {
            var temperature = t0 * Math.Pow(FinalTemperatureRatio, session.Progress);

            var candidate = session.MutateToUnknown(current, MutationStrength);
            var candidateCost = session.Evaluate(candidate);
            var delta = candidateCost - currentCost;

            if (delta <= 0 || (double.IsFinite(delta) && random.NextDouble() < Math.Exp(-delta / temperature)))
            {
                current = candidate;
                currentCost = candidateCost;
            }

            if (session.BestCost < bestCost)
            {
                bestCost = session.BestCost;
                movesSinceBest = 0;
            }
            else if (RestartAfterMoves > 0 && ++movesSinceBest >= RestartAfterMoves)
            {
                current = session.BestState;
                currentCost = session.BestCost;
                movesSinceBest = 0;
            }
        }
    }
}
