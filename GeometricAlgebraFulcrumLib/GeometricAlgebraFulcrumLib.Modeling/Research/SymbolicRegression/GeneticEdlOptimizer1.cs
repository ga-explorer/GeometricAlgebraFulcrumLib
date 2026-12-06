using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Research.SymbolicRegression
{
    /// <summary>
    /// A Genetic Programming optimizer for discovering elementary functions 
    /// using the EDL operator: edl(x,y) = exp(x) / ln(y).
    /// </summary>
    public class GeneticEdlOptimizer1
    {
        // Test points based on transcendental constants to avoid coincidental algebraic matches
        private static readonly Complex X_TEST_1 = new Complex(0.57721566490153286, 0); // Euler-Mascheroni
        private static readonly Complex X_TEST_2 = new Complex(1.2824271291006226, 0);  // Glaisher-Kinkelin
        private const double EPSILON = 1e-10;

        public abstract class EdlNode
        {
            public abstract Complex Evaluate(Complex x);
            public abstract EdlNode Clone();
            public abstract int Complexity();
            public abstract override string ToString();

            // Helper to get all nodes for crossover/mutation
            public void GetNodes(List<EdlNode> nodes)
            {
                nodes.Add(this);
                if (this is OpNode op)
                {
                    op.Left.GetNodes(nodes);
                    op.Right.GetNodes(nodes);
                }
            }
        }

        public class LeafNode(bool isE) : EdlNode
        {
            public bool IsE { get; set; } = isE; // true for 'e', false for 'x'

            public override Complex Evaluate(Complex x) => IsE ? new Complex(Math.E, 0) : x;

            public override EdlNode Clone() => new LeafNode(IsE);

            public override int Complexity() => 1;

            public override string ToString() => IsE ? "e" : "x";
        }

        public class OpNode(EdlNode left, EdlNode right) : EdlNode
        {
            public EdlNode Left { get; set; } = left;
            public EdlNode Right { get; set; } = right;

            public override Complex Evaluate(Complex x)
            {
                var leftVal = Left.Evaluate(x);
                var rightVal = Right.Evaluate(x);

                if (IsInvalid(leftVal) || IsInvalid(rightVal)) return new Complex(double.NaN, double.NaN);
                if (rightVal.Magnitude < 1e-15) return new Complex(double.NaN, double.NaN);

                var logY = Complex.Log(rightVal);
                if (logY.Magnitude < 1e-15) return new Complex(double.NaN, double.NaN);

                return Complex.Exp(leftVal) / logY;
            }

            public override EdlNode Clone() => new OpNode(Left.Clone(), Right.Clone());

            public override int Complexity() => Left.Complexity() + Right.Complexity() + 1;

            public override string ToString() => $"edl({Left}, {Right})";
        }

        private static bool IsInvalid(Complex c) =>
            double.IsNaN(c.Real) || double.IsNaN(c.Imaginary) ||
            double.IsInfinity(c.Real) || double.IsInfinity(c.Imaginary);

        // --- Genetic Algorithm Parameters ---
        public int PopulationSize { get; set; } = 2000;
        public int MaxGenerations { get; set; } = 500;
        public double MutationRate { get; set; } = 0.3;
        public double CrossoverRate { get; set; } = 0.6;
        public int TournamentSize { get; set; } = 5;
        public int MaxInitialDepth { get; set; } = 4;
        public int MaxAbsoluteComplexity { get; set; } = 50;

        private readonly Random _rand = new Random();

        public EdlNode FindOptimalEdlTree(Func<Complex, Complex> targetFunction, string functionName)
        {
            var targetVal1 = targetFunction(X_TEST_1);
            var targetVal2 = targetFunction(X_TEST_2);

            Console.WriteLine($"\n[Genetic Optimizer] Searching for: {functionName}");

            // 1. Initialize Population
            var population = InitializePopulation();
            EdlNode bestOverall = null;
            double bestFitness = -1;

            // 2. Evolution Loop
            for (var gen = 0; gen < MaxGenerations; gen++)
            {
                var fitnessScores = new double[PopulationSize];

                // Evaluate Fitness in Parallel
                Parallel.For(0, PopulationSize, i =>
                {
                    fitnessScores[i] = CalculateFitness(population[i], targetVal1, targetVal2);
                });

                // Track Best
                for (var i = 0; i < PopulationSize; i++)
                {
                    if (fitnessScores[i] > bestFitness)
                    {
                        bestFitness = fitnessScores[i];
                        bestOverall = population[i].Clone();

                        if (bestFitness >= 1.0) // Exact match found
                        {
                            Console.WriteLine($"\n=> EXACT MATCH FOUND at Gen {gen}!");
                            Console.WriteLine($"=> Expression: {bestOverall}");
                            Console.WriteLine($"=> Complexity: {bestOverall.Complexity()}");
                            return bestOverall;
                        }
                    }
                }

                if (gen % 10 == 0)
                {
                    Console.WriteLine($"Gen {gen}: Best Fitness = {bestFitness:F6} | Complexity = {bestOverall.Complexity()} | Expr: {bestOverall}");
                }

                // 3. Selection & Reproduction
                var newPopulation = new EdlNode[PopulationSize];

                // Elitism: keep best 2
                newPopulation[0] = bestOverall.Clone();
                newPopulation[1] = bestOverall.Clone(); // Can mutate this later

                Parallel.For(2, PopulationSize, i =>
                {
                    EdlNode child;
                    var action = GetRandomDouble();

                    if (action < CrossoverRate)
                    {
                        var parent1 = TournamentSelect(population, fitnessScores);
                        var parent2 = TournamentSelect(population, fitnessScores);
                        child = Crossover(parent1, parent2);
                    }
                    else if (action < CrossoverRate + MutationRate)
                    {
                        var parent = TournamentSelect(population, fitnessScores);
                        child = Mutate(parent);
                    }
                    else
                    {
                        // Pass-through
                        child = TournamentSelect(population, fitnessScores).Clone();
                    }

                    // Enforce size limits to prevent bloat
                    if (child.Complexity() > MaxAbsoluteComplexity)
                    {
                        child = GenerateRandomTree(MaxInitialDepth);
                    }

                    newPopulation[i] = child;
                });

                population = newPopulation;
            }

            Console.WriteLine($"\nOptimization finished. Best approximation found:");
            Console.WriteLine($"=> Expression: {bestOverall}");
            Console.WriteLine($"=> Complexity: {bestOverall.Complexity()}");
            return bestOverall;
        }

        private double CalculateFitness(EdlNode tree, Complex target1, Complex target2)
        {
            var val1 = tree.Evaluate(X_TEST_1);
            if (IsInvalid(val1)) return 0;

            var diff1 = Complex.Abs(val1 - target1);
            if (diff1 > 1000) return 0; // Heavily penalize wild divergence

            // If it matches the first point, test the second to ensure identity
            if (diff1 < EPSILON)
            {
                var val2 = tree.Evaluate(X_TEST_2);
                if (IsInvalid(val2)) return 0;

                var diff2 = Complex.Abs(val2 - target2);
                if (diff2 < EPSILON) return 1.0; // Perfect score

                diff1 += diff2; // Penalty for failing second test
            }

            // Fitness is inversely proportional to error, plus a slight penalty for complexity to encourage simpler trees
            var complexityPenalty = tree.Complexity() * 0.0001;
            return 1.0 / (1.0 + diff1 + complexityPenalty);
        }

        private EdlNode TournamentSelect(EdlNode[] pop, double[] fitness)
        {
            var bestIdx = GetRandomInt(pop.Length);
            var bestFit = fitness[bestIdx];

            for (var i = 1; i < TournamentSize; i++)
            {
                var idx = GetRandomInt(pop.Length);
                if (fitness[idx] > bestFit)
                {
                    bestFit = fitness[idx];
                    bestIdx = idx;
                }
            }
            return pop[bestIdx];
        }

        private EdlNode Crossover(EdlNode parent1, EdlNode parent2)
        {
            var child = parent1.Clone();

            var childNodes = new List<EdlNode>();
            child.GetNodes(childNodes);

            var p2Nodes = new List<EdlNode>();
            parent2.GetNodes(p2Nodes);

            if (childNodes.Count < 2 || p2Nodes.Count == 0) return child;

            // Pick a random node in child (skip root to ensure crossover actually happens inside the tree)
            var childReplaceIdx = GetRandomInt(1, childNodes.Count);
            var nodeToReplace = childNodes[childReplaceIdx];

            // Pick random node from parent 2
            var substituteNode = p2Nodes[GetRandomInt(p2Nodes.Count)].Clone();

            ReplaceNode(child, nodeToReplace, substituteNode);
            return child;
        }

        private EdlNode Mutate(EdlNode tree)
        {
            var mutant = tree.Clone();
            var nodes = new List<EdlNode>();
            mutant.GetNodes(nodes);

            if (nodes.Count == 0) return mutant;

            var nodeToReplace = nodes[GetRandomInt(nodes.Count)];
            var newSubTree = GenerateRandomTree(GetRandomInt(1, 3));

            if (nodeToReplace == mutant) return newSubTree; // Mutated at root

            ReplaceNode(mutant, nodeToReplace, newSubTree);
            return mutant;
        }

        private void ReplaceNode(EdlNode root, EdlNode target, EdlNode replacement)
        {
            if (root is OpNode op)
            {
                if (op.Left == target) op.Left = replacement;
                else if (op.Right == target) op.Right = replacement;
                else
                {
                    ReplaceNode(op.Left, target, replacement);
                    ReplaceNode(op.Right, target, replacement);
                }
            }
        }

        private EdlNode[] InitializePopulation()
        {
            var pop = new EdlNode[PopulationSize];
            for (var i = 0; i < PopulationSize; i++)
            {
                pop[i] = GenerateRandomTree(MaxInitialDepth);
            }
            return pop;
        }

        private EdlNode GenerateRandomTree(int maxDepth, int currentDepth = 0)
        {
            if (currentDepth >= maxDepth || GetRandomDouble() < 0.3)
            {
                return new LeafNode(GetRandomDouble() > 0.5); // 50% chance of 'e', 50% 'x'
            }

            return new OpNode(
                GenerateRandomTree(maxDepth, currentDepth + 1),
                GenerateRandomTree(maxDepth, currentDepth + 1)
            );
        }

        // Thread-safe randomness
        private readonly object _randLock = new object();
        private int GetRandomInt(int max) { lock (_randLock) return _rand.Next(max); }
        private int GetRandomInt(int min, int max) { lock (_randLock) return _rand.Next(min, max); }
        private double GetRandomDouble() { lock (_randLock) return _rand.NextDouble(); }

        public static void Example1()
        {
            var optimizer = new GeneticEdlOptimizer1
            {
                PopulationSize = 3000,
                MaxGenerations = 10000
            };

            // E.g., looking for ln(x) or similar
            optimizer.FindOptimalEdlTree(x => Complex.Cos(x), "Math.Cos(x)");
        }
    }
}