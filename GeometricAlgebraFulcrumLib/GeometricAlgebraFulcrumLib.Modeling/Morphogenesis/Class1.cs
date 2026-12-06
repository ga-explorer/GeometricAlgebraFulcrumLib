namespace GeometricAlgebraFulcrumLib.Modeling.Morphogenesis
{
    /// <summary>
    /// Radul's "Cell" - A repository of state representing a physical slot in the array.
    /// It holds an occupant and notifies the network when its state changes.
    /// </summary>
    public class Cell(int index)
    {
        public int Index { get; private set; } = index;
        public AgentPropagator Occupant { get; set; }
    }

    /// <summary>
    /// Radul's "Propagator" combined with the biological "Agent" from Zhang et al.
    /// It contains localized state and the algorithmic rules, acting only when awakened.
    /// </summary>
    public class AgentPropagator(int id, int value, bool isDamaged)
    {
        public int Id { get; private set; } = id;
        public int Value { get; private set; } = value;
        public bool IsDamaged { get; private set; } = isDamaged;

        public int CurrentIndex { get; set; }
        public int TargetIndex { get; set; } = 0; // Baseline starting target for Selection Sort

        /// <summary>
        /// The localized rule execution. Fired only when the Propagator Engine pulls it from the queue.
        /// </summary>
        public void Evaluate(PropagationEngine engine)
        {
            // Hardware/Biological fault simulation
            if (IsDamaged) return;

            var targetCell = engine.Cells[TargetIndex];
            var targetOccupant = targetCell.Occupant;

            // Rule 1: If I am smaller than the occupant in my ideal direction, propose a swap.
            if (Value < targetOccupant.Value)
            {
                engine.ExecuteSwap(CurrentIndex, TargetIndex);
            }
            // Rule 2: If I am larger, shift my attention one cell to the right.
            else if (Value > targetOccupant.Value)
            {
                if (TargetIndex < engine.Cells.Length - 1)
                {
                    TargetIndex++;
                    engine.Wake(this); // I changed my own internal state, so I must re-evaluate on the next tick
                }
            }
            // If equal, do nothing. Reached local steady state.
        }

        /// <summary>
        /// When violently displaced by another agent, reset awareness to re-evaluate the environment.
        /// </summary>
        public void OnDisplaced()
        {
            TargetIndex = 0;
        }
    }

    /// <summary>
    /// The Network/Scheduler. Manages the cells and the asynchronous waking of propagators.
    /// </summary>
    public class PropagationEngine
    {
        public Cell[] Cells { get; private set; }

        // Radul's asynchronous task queue. Propagators only execute if they are in here.
        private Queue<AgentPropagator> _wakeQueue;
        private HashSet<AgentPropagator> _inQueue; // Prevents duplicate queueing in a single tick

        public PropagationEngine(int[] initialValues, double damageProbability = 0.0)
        {
            Cells = new Cell[initialValues.Length];
            _wakeQueue = new Queue<AgentPropagator>();
            _inQueue = [];
            var rng = new Random(42); // Seeded for reproducibility

            // Initialize cells and propagators
            for (var i = 0; i < initialValues.Length; i++)
            {
                Cells[i] = new Cell(i);
                var isDamaged = rng.NextDouble() < damageProbability;
                var agent = new AgentPropagator(id: i, value: initialValues[i], isDamaged: isDamaged);

                WriteToCell(i, agent);
            }
        }

        /// <summary>
        /// Adds a propagator to the event queue to be evaluated.
        /// </summary>
        public void Wake(AgentPropagator agent)
        {
            if (!_inQueue.Contains(agent))
            {
                _wakeQueue.Enqueue(agent);
                _inQueue.Add(agent);
            }
        }

        /// <summary>
        /// Writes an agent to a cell, updating spatial awareness and triggering Wake events.
        /// </summary>
        private void WriteToCell(int cellIndex, AgentPropagator newOccupant)
        {
            Cells[cellIndex].Occupant = newOccupant;
            newOccupant.CurrentIndex = cellIndex;
            Wake(newOccupant);
        }

        /// <summary>
        /// Atomically swaps two agents and wakes both up to re-evaluate their new surroundings.
        /// </summary>
        public void ExecuteSwap(int indexA, int indexB)
        {
            var occupantA = Cells[indexA].Occupant;
            var occupantB = Cells[indexB].Occupant;

            // Reset the displaced agent's target so it re-scans its new environment
            occupantA.OnDisplaced();
            occupantB.OnDisplaced();

            WriteToCell(indexA, occupantB);
            WriteToCell(indexB, occupantA);
        }

        /// <summary>
        /// Drains the queue until steady state (sorted) is reached, or no more moves can be made.
        /// </summary>
        public int RunToSteadyState(int maxCycles = 10000)
        {
            var cycles = 0;
            while (_wakeQueue.Count > 0 && cycles < maxCycles)
            {
                var activeAgent = _wakeQueue.Dequeue();
                _inQueue.Remove(activeAgent);

                activeAgent.Evaluate(this);
                cycles++;
            }
            return cycles;
        }

        public double CalculateSortedness()
        {
            var sortedValues = Cells.Select(c => c.Occupant.Value).OrderBy(v => v).ToArray();
            var correctPositions = Cells.Count(c => c.Occupant.Value == sortedValues[c.Index]);
            return (double)correctPositions / Cells.Length * 100.0;
        }

        public void PrintState()
        {
            Console.WriteLine(string.Join(" ", Cells.Select(c => c.Occupant.Value.ToString().PadLeft(3))));
            Console.WriteLine(string.Join(" ", Cells.Select(c => c.Occupant.IsDamaged ? "[X]" : "   ")));
        }
    }

    class Program
    {
        static void Main()
        {
            int[] rawData = [45, 12, 89, 33, 7, 56, 21, 99, 2, 18, 74, 38];

            Console.WriteLine("--- Propagator Network Morphogenic Sort ---");
            Console.WriteLine("Initial State:");
            Console.WriteLine(string.Join(" ", rawData.Select(v => v.ToString().PadLeft(3))));
            Console.WriteLine();

            // Scenario 1: Perfect Hardware
            var perfectEngine = new PropagationEngine(rawData, damageProbability: 0.0);
            var cycles1 = perfectEngine.RunToSteadyState();

            Console.WriteLine("--- Scenario 1: 0% Damage ---");
            perfectEngine.PrintState();
            Console.WriteLine($"Sortedness: {perfectEngine.CalculateSortedness():F1}%");
            Console.WriteLine($"Reached steady state in {cycles1} propagator evaluations.\n");

            // Scenario 2: 25% Hardware Failure
            var damagedEngine = new PropagationEngine(rawData, damageProbability: 0.25);
            var cycles2 = damagedEngine.RunToSteadyState();

            Console.WriteLine("--- Scenario 2: 25% Damaged Agents ---");
            damagedEngine.PrintState();
            Console.WriteLine($"Sortedness: {damagedEngine.CalculateSortedness():F1}%");
            Console.WriteLine($"Reached steady state in {cycles2} propagator evaluations.");
            Console.WriteLine("Notice how the network naturally routes around failed propagators to achieve partial sorting.");
        }
    }
}