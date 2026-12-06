namespace GeometricAlgebraFulcrumLib.Modeling.Morphogenesis;

/// <summary>
/// The simulation controller that handles the stochastic activation of agents.
/// </summary>
public class SimulationEnvironment
{
    private Agent[] _array;
    private Random _rng;

    public SimulationEnvironment(int[] initialValues, double damageProbability = 0.0)
    {
        _rng = new Random();
        _array = new Agent[initialValues.Length];

        for (var i = 0; i < initialValues.Length; i++)
        {
            var isDamaged = _rng.NextDouble() < damageProbability;
            _array[i] = new Agent(initialValues[i], i, isDamaged);
        }
    }

    /// <summary>
    /// Runs the simulation for a specified number of stochastic ticks.
    /// </summary>
    /// <param name="ticks">Number of times a random agent is activated.</param>
    public void RunSimulation(int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            // Pick a random agent to act, simulating independent asynchronous biological execution
            var randomIndex = _rng.Next(_array.Length);
            var activeAgent = _array[randomIndex];

            activeAgent.Act(_array);
        }
    }

    /// <summary>
    /// Calculates the percentage of elements currently in their correct sorted position.
    /// </summary>
    public double CalculateSortedness()
    {
        var sortedValues = _array.Select(a => a.Value).OrderBy(v => v).ToArray();
        var correctPositions = 0;

        for (var i = 0; i < _array.Length; i++)
        {
            if (_array[i].Value == sortedValues[i]) correctPositions++;
        }

        return (double)correctPositions / _array.Length * 100.0;
    }

    public void PrintState()
    {
        Console.WriteLine(string.Join(" ", _array.Select(a => a.Value.ToString().PadLeft(3))));

        // Optional: Print visual indicators of damaged agents
        Console.WriteLine(string.Join(" ", _array.Select(a => a.IsDamaged ? "[X]" : "   ")));
    }
}