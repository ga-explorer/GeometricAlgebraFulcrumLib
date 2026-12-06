using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Research.SymbolicRegression
{
    public class EdlMultiPointGeneticOptimizer
    {
        // The EdlTree class remains exactly the same as the previous version
        public class EdlTree
        {
            public bool IsLeaf { get; set; }
            public string LeafValue { get; set; } // "x" or "e"
            public EdlTree Left { get; set; }
            public EdlTree Right { get; set; }

            private static readonly Random Rnd = new Random();

            public Complex Evaluate(Complex xVal)
            {
                if (IsLeaf) return LeafValue == "e" ? new Complex(Math.E, 0) : xVal;

                var leftVal = Left.Evaluate(xVal);
                var rightVal = Right.Evaluate(xVal);

                if (rightVal.Magnitude < 1e-15) return new Complex(double.NaN, double.NaN);
                var logRight = Complex.Log(rightVal);
                if (logRight.Magnitude < 1e-15) return new Complex(double.NaN, double.NaN);

                return Complex.Exp(leftVal) / logRight;
            }

            public int GetSize()
            {
                if (IsLeaf) return 1;
                return 1 + Left.GetSize() + Right.GetSize();
            }

            public EdlTree Clone()
            {
                if (IsLeaf) return new EdlTree { IsLeaf = true, LeafValue = LeafValue };
                return new EdlTree { IsLeaf = false, Left = Left.Clone(), Right = Right.Clone() };
            }

            public override string ToString()
            {
                if (IsLeaf) return LeafValue;
                return $"edl({Left}, {Right})";
            }

            public static EdlTree GenerateRandom(int maxDepth)
            {
                if (maxDepth <= 1 || Rnd.NextDouble() < 0.2)
                {
                    return new EdlTree { IsLeaf = true, LeafValue = Rnd.NextDouble() > 0.5 ? "e" : "x" };
                }
                return new EdlTree
                {
                    IsLeaf = false,
                    Left = GenerateRandom(maxDepth - 1),
                    Right = GenerateRandom(maxDepth - 1)
                };
            }

            public EdlTree GetRandomNode()
            {
                var nodes = new List<EdlTree>();
                CollectNodes(this, nodes);
                return nodes[Rnd.Next(nodes.Count)];
            }

            private void CollectNodes(EdlTree node, List<EdlTree> nodes)
            {
                nodes.Add(node);
                if (!node.IsLeaf)
                {
                    CollectNodes(node.Left, nodes);
                    CollectNodes(node.Right, nodes);
                }
            }
        }

        // Define an array of algebraically independent transcendental test points
        // We include a negative point to force complex branch cut evaluation.
        private static readonly Complex[] TEST_POINTS =
        [
            new Complex(0.57721566490153286, 0),  // Euler-Mascheroni constant (positive)
            new Complex(1.2824271291006226, 0),   // Glaisher-Kinkelin constant (positive)
            new Complex(3.1415926535897932, 0),   // Pi (positive)
            new Complex(-0.8642013579, 0)         // Arbitrary negative transcendental
        ];

        private const double EPSILON = 1e-10;
        private static readonly Random Rnd = new Random();

        public int PopulationSize { get; set; } = 2000;
        public int MaxGenerations { get; set; } = 1000;
        public double MutationRate { get; set; } = 0.3;
        public double CrossoverRate { get; set; } = 0.6;
        public double ParsimonyPenalty { get; set; } = 0.001;
        public int TournamentSize { get; set; } = 5;

        public EdlTree Run(Func<Complex, Complex> targetFunction, string functionName)
        {
            // Pre-calculate target values for all test points
            var targetValues = TEST_POINTS.Select(targetFunction).ToArray();

            Console.WriteLine($"\n--- GA Multi-Point Search for {functionName} ---");
            Console.WriteLine($"Testing across {TEST_POINTS.Length} distinct points.");

            var population = new EdlTree[PopulationSize];
            for (var i = 0; i < PopulationSize; i++)
            {
                population[i] = EdlTree.GenerateRandom(maxDepth: 4);
            }

            EdlTree bestOverall = null;
            var bestFitnessOverall = double.MaxValue;

            for (var gen = 1; gen <= MaxGenerations; gen++)
            {
                var fitness = new double[PopulationSize];

                Parallel.For(0, PopulationSize, i =>
                {
                    double totalError = 0;
                    var isInvalid = false;

                    // Evaluate across all test points
                    for (var pt = 0; pt < TEST_POINTS.Length; pt++)
                    {
                        var val = population[i].Evaluate(TEST_POINTS[pt]);

                        // If it fails on ANY point, the whole tree is invalid
                        if (double.IsNaN(val.Real) || double.IsInfinity(val.Real) ||
                            double.IsNaN(val.Imaginary) || double.IsInfinity(val.Imaginary))
                        {
                            isInvalid = true;
                            break;
                        }

                        totalError += Complex.Abs(val - targetValues[pt]);
                    }

                    if (isInvalid)
                    {
                        fitness[i] = double.MaxValue;
                    }
                    else
                    {
                        var meanAbsoluteError = totalError / TEST_POINTS.Length;
                        fitness[i] = meanAbsoluteError + (population[i].GetSize() * ParsimonyPenalty);
                    }
                });

                var bestIdx = Array.IndexOf(fitness, fitness.Min());
                if (fitness[bestIdx] < bestFitnessOverall)
                {
                    bestFitnessOverall = fitness[bestIdx];
                    bestOverall = population[bestIdx].Clone();

                    // Recalculate pure error without the parsimony penalty for display
                    double pureTotalError = 0;
                    for (var pt = 0; pt < TEST_POINTS.Length; pt++)
                    {
                        pureTotalError += Complex.Abs(bestOverall.Evaluate(TEST_POINTS[pt]) - targetValues[pt]);
                    }
                    var pureMAE = pureTotalError / TEST_POINTS.Length;

                    Console.WriteLine($"Gen {gen}: Best MAE = {pureMAE:E3}, Size = {bestOverall.GetSize()} | Expr: {bestOverall}");

                    // If the Mean Absolute Error across all points is within our epsilon tolerance, we found it
                    if (pureMAE < EPSILON)
                    {
                        Console.WriteLine("=> Target Precision Reached Across All Points!");
                        return bestOverall;
                    }
                }

                // Crossover & Mutation logic remains the same
                var nextGen = new EdlTree[PopulationSize];
                var eliteCount = PopulationSize / 20;
                var sortedIndices = fitness.Select((val, idx) => new { val, idx })
                                           .OrderBy(x => x.val)
                                           .Select(x => x.idx).ToArray();

                for (var i = 0; i < eliteCount; i++)
                {
                    nextGen[i] = population[sortedIndices[i]].Clone();
                }

                for (var i = eliteCount; i < PopulationSize; i++)
                {
                    var p = Rnd.NextDouble();
                    if (p < CrossoverRate)
                        nextGen[i] = Crossover(TournamentSelect(population, fitness), TournamentSelect(population, fitness));
                    else if (p < CrossoverRate + MutationRate)
                        nextGen[i] = Mutate(TournamentSelect(population, fitness));
                    else
                        nextGen[i] = TournamentSelect(population, fitness).Clone();
                }

                population = nextGen;
            }

            Console.WriteLine("Max generations reached.");
            return bestOverall;
        }

        private EdlTree TournamentSelect(EdlTree[] population, double[] fitness)
        {
            var bestIdx = Rnd.Next(population.Length);
            for (var i = 1; i < TournamentSize; i++)
            {
                var idx = Rnd.Next(population.Length);
                if (fitness[idx] < fitness[bestIdx]) bestIdx = idx;
            }
            return population[bestIdx];
        }

        private EdlTree Crossover(EdlTree parent1, EdlTree parent2)
        {
            var child = parent1.Clone();
            var nodeToReplace = child.GetRandomNode();
            var donorNode = parent2.GetRandomNode().Clone();

            nodeToReplace.IsLeaf = donorNode.IsLeaf;
            nodeToReplace.LeafValue = donorNode.LeafValue;
            nodeToReplace.Left = donorNode.Left;
            nodeToReplace.Right = donorNode.Right;

            return child;
        }

        private EdlTree Mutate(EdlTree parent)
        {
            var child = parent.Clone();
            var nodeToMutate = child.GetRandomNode();
            var randomSubtree = EdlTree.GenerateRandom(maxDepth: 3);

            nodeToMutate.IsLeaf = randomSubtree.IsLeaf;
            nodeToMutate.LeafValue = randomSubtree.LeafValue;
            nodeToMutate.Left = randomSubtree.Left;
            nodeToMutate.Right = randomSubtree.Right;

            return child;
        }
    
        public static void Example1()
        {
            var optimizer = new EdlMultiPointGeneticOptimizer();

            // Because we evaluate across negative numbers now, we need to test functions 
            // that are valid across the complex plane.
            optimizer.Run(x => Complex.Cos(x), "Math.Cos(x)");
        }
    }
}