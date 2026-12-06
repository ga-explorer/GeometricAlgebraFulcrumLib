using System.Collections.Concurrent;
using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Research.SymbolicRegression
{
    /// <summary>
    /// Based on the paper:
    /// "All elementary functions from a single operator"
    /// https://arxiv.org/abs/2603.21852
    /// </summary>
    public class DfsEdlOptimizer
    {
        /// <summary>
        /// Helper struct to ensure stable hashing of floating-point complex numbers in our HashSet
        /// </summary>
        public readonly struct RoundedComplex(Complex c, int decimals = 10) : IEquatable<RoundedComplex>
        {
            public readonly double R = Math.Round(c.Real, decimals);
            public readonly double I = Math.Round(c.Imaginary, decimals);

            public bool Equals(RoundedComplex other) => R == other.R && I == other.I;
            public override int GetHashCode() => HashCode.Combine(R, I);
        }

        public class EdlNode(string expression, Complex valueAtTestPoint, int complexity)
        {
            public string Expression { get; } = expression;
            public Complex ValueAtTestPoint { get; } = valueAtTestPoint;
            public int Complexity { get; } = complexity;
        }

        // Euler-Mascheroni constant as a complex number
        private static readonly Complex X_TEST = new Complex(0.57721566490153286, 0);

        // Tolerance for equality check (adjust to 1e-30 if using 256-bit libraries)
        private const double EPSILON = 1e-10;

        /// <summary>
        /// Finds the shortest edl(x,y) tree that matches the target Math function using parallelization.
        /// </summary>
        public static EdlNode FindOptimalEdlTree(Func<Complex, Complex> targetFunction, string functionName, int maxComplexity = 20)
        {
            var targetValue = targetFunction(X_TEST);
            Console.WriteLine($"\nSearching for: {functionName}");
            Console.WriteLine($"Target value at x={X_TEST.Real}: {targetValue}");

            var nodesByComplexity = new Dictionary<int, ConcurrentBag<EdlNode>>();
            var seenValues = new ConcurrentDictionary<RoundedComplex, byte>();

            // Initialize Level 1
            var initialNodes = new List<EdlNode>
            {
                new EdlNode("e", new Complex(Math.E, 0), 1),
                new EdlNode("x", X_TEST, 1)
            };

            nodesByComplexity[1] = new ConcurrentBag<EdlNode>(initialNodes);
            foreach (var node in initialNodes)
            {
                seenValues.TryAdd(new RoundedComplex(node.ValueAtTestPoint), 0);
            }

            // Iterate through increasing complexity
            for (var currentComp = 2; currentComp <= maxComplexity; currentComp++)
            {
                nodesByComplexity[currentComp] = [];
                Console.WriteLine($"Evaluating complexity {currentComp}...");

                // Token to cancel parallel loops immediately when a solution is found
                using var cts = new CancellationTokenSource();
                EdlNode foundSolution = null;

                // EDL Complexity = Comp(Left) + Comp(Right) + 1
                for (var leftComp = 1; leftComp < currentComp; leftComp++)
                {
                    if (cts.IsCancellationRequested) break;

                    var rightComp = currentComp - leftComp - 1;
                    if (rightComp < 1) continue;

                    var leftNodes = nodesByComplexity[leftComp].ToArray();
                    var rightNodes = nodesByComplexity[rightComp].ToArray();

                    var parallelOptions = new ParallelOptions
                    {
                        MaxDegreeOfParallelism = Environment.ProcessorCount,
                        CancellationToken = cts.Token
                    };

                    try
                    {
                        Parallel.ForEach(leftNodes, parallelOptions, leftNode =>
                        {
                            foreach (var rightNode in rightNodes)
                            {
                                if (cts.IsCancellationRequested) return;

                                var val = CalculateEdl(leftNode.ValueAtTestPoint, rightNode.ValueAtTestPoint);

                                if (IsInvalid(val)) continue;

                                // Check if we found the target
                                if (Complex.Abs(val - targetValue) < EPSILON)
                                {
                                    var finalExpr = $"edl({leftNode.Expression}, {rightNode.Expression})";
                                    foundSolution = new EdlNode(finalExpr, val, currentComp);
                                    cts.Cancel(); // Signal all threads to stop
                                    return;
                                }

                                // Prune branches we've already evaluated
                                var roundedKey = new RoundedComplex(val);
                                if (seenValues.TryAdd(roundedKey, 0))
                                {
                                    var expr = $"edl({leftNode.Expression}, {rightNode.Expression})";
                                    nodesByComplexity[currentComp].Add(new EdlNode(expr, val, currentComp));
                                }
                            }
                        });
                    }
                    catch (OperationCanceledException)
                    {
                        // Expected when we find a solution and cancel the parallel loop
                    }
                }

                if (foundSolution != null)
                {
                    Console.WriteLine($"=> Found optimal tree (Complexity {currentComp}): {foundSolution.Expression}");
                    return foundSolution;
                }

                Console.WriteLine($"   Nodes at complexity {currentComp}: {nodesByComplexity[currentComp].Count}");
            }

            Console.WriteLine($"No tree found within complexity {maxComplexity}.");
            return null;
        }

        private static Complex CalculateEdl(Complex x, Complex y)
        {
            // edl(x,y) = exp(x) / ln(y)
            // Note: In the complex domain, we use the principal branch of the logarithm.

            // Protect against log(0)
            if (y.Magnitude < 1e-15) return new Complex(double.NaN, double.NaN);

            var logY = Complex.Log(y);

            // Protect against division by zero (when y = 1)
            if (logY.Magnitude < 1e-15) return new Complex(double.NaN, double.NaN);

            return Complex.Exp(x) / logY;
        }

        private static bool IsInvalid(Complex c)
        {
            return double.IsNaN(c.Real) || double.IsNaN(c.Imaginary) ||
                   double.IsInfinity(c.Real) || double.IsInfinity(c.Imaginary);
        }

        public static void Example1()
        {
            // Example 1: Finding ln(x) using complex math
            // Target: ln(x)
            FindOptimalEdlTree(x => Complex.Cos(x), "Math.Log(x)");

            // Example 2: Finding a complex trigonometric reduction
            // e.g., cos(x) = (e^(ix) + e^(-ix)) / 2 
            // Note: Reconstructing highly complex functions like cos(x) requires deep trees 
            // and might take time depending on your hardware!
            // ParallelEdlOptimizer.FindOptimalEdlTree(x => Complex.Cos(x), "Math.Cos(x)");
        }
    }

}