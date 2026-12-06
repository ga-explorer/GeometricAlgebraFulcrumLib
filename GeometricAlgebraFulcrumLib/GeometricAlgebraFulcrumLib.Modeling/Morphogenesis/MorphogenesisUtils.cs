namespace GeometricAlgebraFulcrumLib.Modeling.Morphogenesis
{
    public static class MorphogenesisUtils
    {
        public static void Example1()
        {
            // 1. Initialize an unsorted array
            int[] rawData = [45, 12, 89, 33, 7, 56, 21, 99, 2, 18, 74, 38];

            Console.WriteLine("--- Cell-View Selection Sort Simulation ---");
            Console.WriteLine("Initial State:");
            Console.WriteLine(string.Join(" ", rawData.Select(v => v.ToString().PadLeft(3))));
            Console.WriteLine();

            // 2. Setup simulation: 20% of the agents are 'damaged' (cannot execute rules)
            var sim = new SimulationEnvironment(rawData, damageProbability: 0.20);

            // 3. Run simulation in intervals to observe emergent sorting
            const int ticksPerInterval = 100;
            const int totalIntervals = 10;

            for (var step = 1; step <= totalIntervals; step++)
            {
                sim.RunSimulation(ticksPerInterval);
                Console.WriteLine($"State after {step * ticksPerInterval} random agent activations:");
                sim.PrintState();
                Console.WriteLine($"Sortedness: {sim.CalculateSortedness():F1}%\n");
            }

            Console.WriteLine("Notice how the array achieves high sortedness despite 20% of agents suffering total hardware failure.");
        }
    }
}