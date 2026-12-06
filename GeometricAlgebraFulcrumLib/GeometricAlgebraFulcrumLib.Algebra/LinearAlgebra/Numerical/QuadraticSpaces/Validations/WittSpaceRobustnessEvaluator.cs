using System.Diagnostics;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Validations
{
    /// <summary>
    /// A comprehensive evaluation suite to compare the numerical stability and robustness 
    /// of WittSpace (block-diagonal null basis) against MetricSpace (canonical diagonal basis).
    /// </summary>
    public class WittSpaceRobustnessEvaluator
    {
        // The standard diagonal pseudo-Euclidean metric space representation
        public CanonicalQuadraticSpace DiagonalSpace { get; }
        
        // The isomorphic Witt space representation using hyperbolic null planes
        public WittQuadraticSpace WittSpace { get; }
        
        public int Dimensions { get; }
        private readonly Random _random;

        
        /// <summary>
        /// Initializes the robustness evaluator for a given signature.
        /// </summary>
        /// <param name="p">Number of positive dimensions.</param>
        /// <param name="q">Number of negative dimensions.</param>
        /// <param name="seed">Random seed for reproducible evaluations.</param>
        public WittSpaceRobustnessEvaluator(int p, int q, int seed = 42)
        {
            // MetricSpace.Witt creates a canonical diagonal space mapping for the signature
            DiagonalSpace = CanonicalQuadraticSpace.Witt(p, q);
            
            // WittSpace creates the block-diagonal representation matching the same signature
            WittSpace = WittQuadraticSpace.Witt(p, q);
            
            Dimensions = p + q;
            _random = new Random(seed);
        }

        
        /// <summary>
        /// Generates a random dense vector for testing.
        /// </summary>
        private DenseVector GenerateRandomVector()
        {
            var arr = new double[Dimensions];
            for (int i = 0; i < Dimensions; i++)
            {
                // Range [-10, 10] to stress floating-point boundaries
                arr[i] = (_random.NextDouble() * 20.0) - 10.0;
            }
            return DenseVector.OfArray(arr);
        }

        
        /// <summary>
        /// Evaluates the consistency of the DistanceSquared formula: ||u - v||^2 == ||u||^2 + ||v||^2 - 2&lt;u,v>
        /// Both MetricSpace and WittSpace compute norms and inner products differently.
        /// </summary>
        public (double MetricError, double WittError) EvaluateDistanceAndInnerProductConsistency(int iterations = 1000)
        {
            double diagMaxError = 0;
            double wittMaxError = 0;
            
            for (int i = 0; i < iterations; i++)
            {
                var u = GenerateRandomVector();
                var v = GenerateRandomVector();
                
                // Evaluate MetricSpace consistency
                var dNormSq = DiagonalSpace.NormSquared(u) + DiagonalSpace.NormSquared(v);
                var dInner = DiagonalSpace.InnerProduct(u, v);
                var dDist = DiagonalSpace.DistanceSquared(u, v);
                var dError = Math.Abs(dDist - (dNormSq - 2 * dInner));
                diagMaxError = Math.Max(diagMaxError, dError);
                
                // Evaluate WittSpace consistency
                var wNormSq = WittSpace.NormSquared(u) + WittSpace.NormSquared(v);
                var wInner = WittSpace.InnerProduct(u, v);
                var wDist = WittSpace.DistanceSquared(u, v);
                var wError = Math.Abs(wDist - (wNormSq - 2 * wInner));
                wittMaxError = Math.Max(wittMaxError, wError);
            }

            return (diagMaxError, wittMaxError);
        }

        /// <summary>
        /// Evaluates numerical drift when validating metric-orthogonal isometries (Q^T * M * Q = M).
        /// </summary>
        public (double MetricError, double WittError) EvaluateMetricOrthogonalityPrecision(int iterations = 500)
        {
            double maxDiagError = 0;
            double maxWittError = 0;
            
            for (int i = 0; i < iterations; i++)
            {
                var diagQ = DiagonalSpace.RandomOrthonormalMatrix(_random);
                var wittQ = WittSpace.RandomOrthonormalMatrix(_random);
                
                var diagM = DiagonalSpace.MetricMatrix;
                var diagResidual = (diagQ.Transpose() * diagM * diagQ) - diagM;
                maxDiagError = Math.Max(maxDiagError, diagResidual.L2Norm());
                
                var wittM = WittSpace.MetricMatrix;
                var wittResidual = (wittQ.Transpose() * wittM * wittQ) - wittM;
                maxWittError = Math.Max(maxWittError, wittResidual.L2Norm());
            }

            return (maxDiagError, maxWittError);
        }

        /// <summary>
        /// Evaluates the precision of the Lie Algebra metric skew-symmetry definition (M * B + B^T * M = 0).
        /// </summary>
        public (double MetricError, double WittError) EvaluateGeneratorSkewSymmetry(int iterations = 500)
        {
            double diagMaxSymmetryError = 0;
            double wittMaxSymmetryError = 0;
            
            for (int i = 0; i < iterations; i++)
            {
                var diagB = DiagonalSpace.RandomBivectorIsometryGeneratorMatrix(_random, -5, 5); 
                var wittB = WittSpace.RandomBivectorIsometryGeneratorMatrix(_random, -5, 5); 
                
                var diagM = DiagonalSpace.MetricMatrix;
                var dRes = (diagM * diagB) + (diagB.Transpose() * diagM);
                diagMaxSymmetryError = Math.Max(diagMaxSymmetryError, dRes.L2Norm());
                
                var wittM = WittSpace.MetricMatrix;
                var wRes = (wittM * wittB) + (wittB.Transpose() * wittM);
                wittMaxSymmetryError = Math.Max(wittMaxSymmetryError, wRes.L2Norm());
            }

            return (diagMaxSymmetryError, wittMaxSymmetryError);
        }

        /// <summary>
        /// Evaluates if vector norms are preserved after applying random metric rotations (boosts).
        /// </summary>
        public (double MetricError, double WittError) EvaluateNormPreservationUnderIsometry(int iterations = 1000)
        {
            double diagMaxDrift = 0;
            double wittMaxDrift = 0;
            
            for (int i = 0; i < iterations; i++)
            {
                var v = GenerateRandomVector();
                
                var diagQ = DiagonalSpace.RandomOrthonormalMatrix(_random);
                var wittQ = WittSpace.RandomOrthonormalMatrix(_random);
                
                var diagVRotated = diagQ * v;
                var wittVRotated = wittQ * v;
                
                var diagNormOriginal = DiagonalSpace.NormSquared(v);
                var diagNormRotated = DiagonalSpace.NormSquared(diagVRotated);
                diagMaxDrift = Math.Max(diagMaxDrift, Math.Abs(diagNormOriginal - diagNormRotated));
                
                var wittNormOriginal = WittSpace.NormSquared(v);
                var wittNormRotated = WittSpace.NormSquared(wittVRotated);
                wittMaxDrift = Math.Max(wittMaxDrift, Math.Abs(wittNormOriginal - wittNormRotated));
            }

            return (diagMaxDrift, wittMaxDrift);
        }

        /// <summary>
        /// Evaluates the precision of the rotor exponential and logarithm round-trip (B -> exp(B) -> Log(exp(B)) == B).
        /// </summary>
        public (double MetricError, double WittError) EvaluateRotorLogarithmPrecision(int iterations = 100)
        {
            double diagMaxError = 0;
            double wittMaxError = 0;

            for (int i = 0; i < iterations; i++)
            {
                // Generate Random Bivector (small coefficients to ensure numerical stability)
                var diagC = DiagonalSpace.RandomBivector(_random, -0.5, 0.5).CoefficientsMatrix;
                var wittC = WittSpace.RandomBivector(_random, -0.5, 0.5).CoefficientsMatrix;

                // Compute Rotor = exp(Bivector)
                var diagR = DiagonalSpace.SimilitudeFromBivectorCoefficientsMatrix(diagC).GetIsometryMatrix();
                var wittR = WittSpace.SimilitudeFromBivectorCoefficientsMatrix(wittC).GetIsometryMatrix();

                Debug.Assert(
                    DiagonalSpace.IsMetricIsometry(diagR)
                );

                Debug.Assert(
                    WittSpace.IsMetricIsometry(wittR)
                );

                // Compute Logarithm
                var diagLogC = DiagonalSpace.BivectorFromRotorMatrix(diagR).CoefficientsMatrix;
                var wittLogC = WittSpace.BivectorFromRotorMatrix(wittR).CoefficientsMatrix;

                // Check Error
                var dError = (diagC - diagLogC).L2Norm();
                var wError = (wittC - wittLogC).L2Norm();

                diagMaxError = Math.Max(diagMaxError, dError);
                wittMaxError = Math.Max(wittMaxError, wError);
            }

            return (diagMaxError, wittMaxError);
        }

        /// <summary>
        /// Evaluates the precision of mapping vectors using Similitudes versus raw matrix multiplication.
        /// </summary>
        public (double MetricError, double WittError) EvaluateSimilitudeMappingPrecision(int iterations = 1000)
        {
            double diagMaxError = 0;
            double wittMaxError = 0;

            for (int i = 0; i < iterations; i++)
            {
                var v = GenerateRandomVector();
                var diagQ = DiagonalSpace.RandomOrthonormalMatrix(_random);
                var wittQ = WittSpace.RandomOrthonormalMatrix(_random);

                // Generate Similitudes
                var diagSim = DiagonalSpace.SimilitudeFromIsometryMatrix(diagQ, 1.0);
                var wittSim = WittSpace.SimilitudeFromIsometryMatrix(wittQ, 1.0);

                // Matrix Mapping
                var diagMappedMatrix = diagQ * v;
                var wittMappedMatrix = wittQ * v;

                // Similitude Mapping
                var diagMappedSim = diagSim.MapVector(v);
                var wittMappedSim = wittSim.MapVector(v);

                // Check Error
                var dError = (diagMappedMatrix - diagMappedSim).L2Norm();
                var wError = (wittMappedMatrix - wittMappedSim).L2Norm();

                diagMaxError = Math.Max(diagMaxError, dError);
                wittMaxError = Math.Max(wittMaxError, wError);
            }

            return (diagMaxError, wittMaxError);
        }

        /// <summary>
        /// Evaluates the precision of the Bivector Inner Product against the analytical trace formula.
        /// </summary>
        public (double MetricError, double WittError) EvaluateBivectorInnerProductPrecision(int iterations = 500)
        {
            double diagMaxError = 0;
            double wittMaxError = 0;

            for (int i = 0; i < iterations; i++)
            {
                var diagB1 = DiagonalSpace.RandomBivector(_random, -2.0, 2.0);
                var diagB2 = DiagonalSpace.RandomBivector(_random, -2.0, 2.0);
                
                var wittB1 = WittSpace.RandomBivector(_random, -2.0, 2.0);
                var wittB2 = WittSpace.RandomBivector(_random, -2.0, 2.0);

                // Compute Inner Product using specialized metric implementations
                var dIp = diagB1.InnerProduct(diagB2);
                var wIp = wittB1.InnerProduct(wittB2);

                // Manual Trace: Tr(L1 * L2)
                var dL1 = diagB1.GetIsometryGeneratorMatrix();
                var dL2 = diagB2.GetIsometryGeneratorMatrix();
                var dTrace = (dL1 * dL2).Trace();
                var dManualIp = -0.5 * dTrace;

                var wL1 = wittB1.GetIsometryGeneratorMatrix();
                var wL2 = wittB2.GetIsometryGeneratorMatrix();
                var wTrace = (wL1 * wL2).Trace();
                var wManualIp = -0.5 * wTrace;

                var dError = Math.Abs(dIp - dManualIp);
                var wError = Math.Abs(wIp - wManualIp);

                diagMaxError = Math.Max(diagMaxError, dError);
                wittMaxError = Math.Max(wittMaxError, wError);
            }

            return (diagMaxError, wittMaxError);
        }

        /// <summary>
        /// Evaluates the accuracy of decomposing a randomly scaled isometry into a Similitude.
        /// </summary>
        public (double MetricError, double WittError) EvaluateSimilarityDecompositionAccuracy(int iterations = 500)
        {
            double diagMaxError = 0;
            double wittMaxError = 0;

            for (int i = 0; i < iterations; i++)
            {
                var diagQ = DiagonalSpace.RandomOrthonormalMatrix(_random);
                var wittQ = WittSpace.RandomOrthonormalMatrix(_random);
                
                double scale = 2.5; // Fixed scale for consistency

                var diagA = diagQ * scale;
                var wittA = wittQ * scale;

                var diagSim = DiagonalSpace.SimilitudeFromSimilarityMatrix(diagA);
                var wittSim = WittSpace.SimilitudeFromSimilarityMatrix(wittA);

                var dReconstructed = diagSim.GetSimilarityMatrix();
                var wReconstructed = wittSim.GetSimilarityMatrix();

                var dError = (diagA - dReconstructed).L2Norm();
                var wError = (wittA - wReconstructed).L2Norm();

                diagMaxError = Math.Max(diagMaxError, dError);
                wittMaxError = Math.Max(wittMaxError, wError);
            }

            return (diagMaxError, wittMaxError);
        }

        /// <summary>
        /// Executes the full benchmark suite and returns a formatted report.
        /// </summary>
        public string RunFullEvaluation()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"--- Quadratic Space Robustness Evaluation ---");
            sb.AppendLine($"Dimensions: {Dimensions} (p: {WittSpace.PositiveDimensions}, q: {WittSpace.NegativeDimensions})");
            sb.AppendLine("---------------------------------------------");

            // Test 1
            var (dConsistent, wConsistent) = EvaluateDistanceAndInnerProductConsistency();
            sb.AppendLine("[1] Distance / Inner Product Consistency (Max Residual)");
            sb.AppendLine($"    MetricSpace: {dConsistent:E4}");
            sb.AppendLine($"    WittSpace:   {wConsistent:E4}");
            sb.AppendLine();

            // Test 2
            var (dOrtho, wOrtho) = EvaluateMetricOrthogonalityPrecision();
            sb.AppendLine("[2] Isometry Metric-Orthogonality Drift (Max Residual)");
            sb.AppendLine($"    MetricSpace: {dOrtho:E4}");
            sb.AppendLine($"    WittSpace:   {wOrtho:E4}");
            sb.AppendLine();

            // Test 3
            var (dSkew, wSkew) = EvaluateGeneratorSkewSymmetry();
            sb.AppendLine("[3] Lie Algebra Skew-Symmetry Drift (Max Residual)");
            sb.AppendLine($"    MetricSpace: {dSkew:E4}");
            sb.AppendLine($"    WittSpace:   {wSkew:E4}");
            sb.AppendLine();

            // Test 4
            var (dNorm, wNorm) = EvaluateNormPreservationUnderIsometry();
            sb.AppendLine("[4] Norm Preservation Under Rotations (Max Drift)");
            sb.AppendLine($"    MetricSpace: {dNorm:E4}");
            sb.AppendLine($"    WittSpace:   {wNorm:E4}");
            sb.AppendLine();

            // Test 5
            var (dLog, wLog) = EvaluateRotorLogarithmPrecision();
            sb.AppendLine("[5] Rotor Exponential / Logarithm Round-Trip (Max Residual)");
            sb.AppendLine($"    MetricSpace: {dLog:E4}");
            sb.AppendLine($"    WittSpace:   {wLog:E4}");
            sb.AppendLine();

            // Test 6
            var (dMap, wMap) = EvaluateSimilitudeMappingPrecision();
            sb.AppendLine("[6] Similitude Vector Mapping Precision (Max Residual)");
            sb.AppendLine($"    MetricSpace: {dMap:E4}");
            sb.AppendLine($"    WittSpace:   {wMap:E4}");
            sb.AppendLine();

            // Test 7
            var (dBip, wBip) = EvaluateBivectorInnerProductPrecision();
            sb.AppendLine("[7] Bivector Inner Product Consistency (Max Residual)");
            sb.AppendLine($"    MetricSpace: {dBip:E4}");
            sb.AppendLine($"    WittSpace:   {wBip:E4}");
            sb.AppendLine();

            // Test 8
            var (dSim, wSim) = EvaluateSimilarityDecompositionAccuracy();
            sb.AppendLine("[8] Similarity Matrix Decomposition Accuracy (Max Residual)");
            sb.AppendLine($"    MetricSpace: {dSim:E4}");
            sb.AppendLine($"    WittSpace:   {wSim:E4}");
            sb.AppendLine("---------------------------------------------");

            return sb.ToString();
        }

        public static void TestEvaluation()
        {
            var evaluator = new WittSpaceRobustnessEvaluator(5, 2);
            Console.WriteLine(evaluator.RunFullEvaluation());
        }
    }
}