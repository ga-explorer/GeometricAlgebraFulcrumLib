using System.Diagnostics;
using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.BitManipulation;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions
{
    /// <summary>
    /// Comprehensive tests and validation for the Bivector Schur Decomposition framework
    /// using the new sparse API.
    /// </summary>
    public class SparseSkewSymmetricMatrixSchurReductionValidations2
    {
        private readonly XGaFloat64Processor _processor = XGaFloat64Processor.Euclidean;
        private const double Tolerance = 1e-10;

        /// <summary>
        /// Run all comprehensive tests
        /// </summary>
        public void ValidateAll()
        {
            Console.WriteLine("=== Bivector Schur Decomposition Tests (New API) ===\n");
            
            TestFunctions();
            TestConversionOperations();
            TestFullDecomposition2D();
            TestFullDecomposition4D();
            TestSkewSymmetricMatrixDecomposition();
            TestGeometricInterpretation();
            TestPerformance();
            
            Console.WriteLine("=== All Tests Completed ===");
        }

        /// <summary>
        /// Test conversion operations between matrices and bivectors
        /// </summary>
        public void TestConversionOperations()
        {
            Console.WriteLine("--- Testing Conversion Operations ---");
            
            var framework = new SparseSkewSymmetricMatrixSchurReduction(3);
            
            // Create a simple 3x3 skew-symmetric matrix
            var matrix = (new double[,]
            {
                {  0,  2, -1 },
                { -2,  0,  3 },
                {  1, -3,  0 }
            }).ToMathNetDenseMatrix();
            
            Console.WriteLine("Original Matrix:");
            Console.WriteLine(matrix);
            
            // Convert to bivector and back
            var bivector = _processor.MatrixToBivector(matrix, framework.Options.Tolerance);
            var reconstructed = bivector.ToSkewSymmetricMatrix();
            
            Console.WriteLine("\nBivector representation:");
            Console.WriteLine(bivector.ToString());
            
            Console.WriteLine("\nReconstructed Matrix:");
            Console.WriteLine(reconstructed);
            
            // Verify conversion accuracy
            var conversionError = (matrix - reconstructed).L2Norm();
            Console.WriteLine($"Conversion error: {conversionError:E}");
            Console.WriteLine($"Conversion test: {(conversionError < Tolerance ? "PASSED" : "FAILED")}\n");
        }

        /// <summary>
        /// Test full decomposition on a 2D case (simple rotation)
        /// </summary>
        public void TestFullDecomposition2D()
        {
            Console.WriteLine("--- Testing Full 2D Decomposition ---");
            
            var framework = new SparseSkewSymmetricMatrixSchurReduction(2);
            
            // Create a simple 2D bivector (pure rotation in xy-plane)
            var bivector = _processor.VectorTerm(0).Op(_processor.VectorTerm(1)).Times(3.0);
            
            Console.WriteLine("Original 2D bivector (3 * e₀∧e₁):");
            Console.WriteLine(bivector.ToString());
            
            try
            {
                var stopwatch = Stopwatch.StartNew();
                var result = framework.Decompose(bivector);
                stopwatch.Stop();

                Console.WriteLine($"\nDecomposition time: {stopwatch.ElapsedMilliseconds} ms");
                Console.WriteLine($"Success: {result.Success}");
                Console.WriteLine($"Off‑block error: {result.OffBlockError:E}");
                Console.WriteLine($"Norm preservation error: {result.NormPreservationError:E}");
                
                // Verify reconstruction
                var reconstructed = result.ReconstructOriginal(result.Canonical);
                var error = reconstructed.DifferenceNormSquared(result.Original);
                var isAccurate = error < Tolerance;

                Console.WriteLine($"Reconstruction error (norm²): {error:E}");
                Console.WriteLine($"Decomposition accurate: {isAccurate}");
                Console.WriteLine($"2D decomposition test: {(isAccurate ? "PASSED" : "FAILED")}\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"2D decomposition test: FAILED - {ex.Message}\n");
            }
        }

        /// <summary>
        /// Test full decomposition on a 4D case with two orthogonal planes
        /// </summary>
        public void TestFullDecomposition4D()
        {
            Console.WriteLine("--- Testing Full 4D Decomposition ---");
            
            var framework = new SparseSkewSymmetricMatrixSchurReduction(4);
            
            // Create a 4D bivector with two orthogonal rotation planes
            var composer = _processor.CreateBivectorComposer();
            composer.SetBivectorTerm(0, 1, 2.0);  // Rotation in e₀∧e₁ plane
            composer.SetBivectorTerm(2, 3, 1.5);  // Rotation in e₂∧e₃ plane
            
            var bivector = composer.GetBivector();
            
            Console.WriteLine("Original 4D bivector (2*e₀∧e₁ + 1.5*e₂∧e₃):");
            Console.WriteLine(bivector.ToString());
            
            try
            {
                var stopwatch = Stopwatch.StartNew();
                var result = framework.Decompose(bivector);
                stopwatch.Stop();

                Console.WriteLine($"\nDecomposition time: {stopwatch.ElapsedMilliseconds} ms");
                Console.WriteLine($"Success: {result.Success}");
                Console.WriteLine($"Off‑block error: {result.OffBlockError:E}");
                Console.WriteLine($"Norm preservation error: {result.NormPreservationError:E}");

                // This should already be in canonical form (orthogonal planes)
                var reconstructed = result.ReconstructOriginal(result.Canonical);
                var error = reconstructed.DifferenceNormSquared(result.Original);
                var isAccurate = error < Tolerance;

                Console.WriteLine($"Reconstruction error (norm²): {error:E}");
                Console.WriteLine($"Decomposition accurate: {isAccurate}");
                Console.WriteLine($"4D decomposition test: {(isAccurate ? "PASSED" : "FAILED")}\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"4D decomposition test: FAILED - {ex.Message}\n");
            }
        }

        /// <summary>
        /// Test matrix-based decomposition interface
        /// </summary>
        public void TestSkewSymmetricMatrixDecomposition()
        {
            Console.WriteLine("--- Testing Matrix Decomposition Interface ---");
            
            var framework = new SparseSkewSymmetricMatrixSchurReduction(3);
            
            var matrix = (new double[,]
            {
                {  0,  1, -2 },
                { -1,  0,  3 },
                {  2, -3,  0 }
            }).ToMathNetDenseMatrix();
            
            Console.WriteLine("Original skew-symmetric matrix:");
            Console.WriteLine(matrix);
            
            try
            {
                var stopwatch = Stopwatch.StartNew();
                var result = framework.Decompose(matrix);
                stopwatch.Stop();

                Console.WriteLine($"\nDecomposition time: {stopwatch.ElapsedMilliseconds} ms");
                Console.WriteLine($"Success: {result.Success}");
                Console.WriteLine($"Off‑block error: {result.OffBlockError:E}");
                Console.WriteLine($"Norm preservation error: {result.NormPreservationError:E}");

                // Convert canonical back to matrix
                var schurMatrix = result.Canonical.ToDenseMatrix();
                Console.WriteLine("\nSchur form matrix:");
                Console.WriteLine(schurMatrix);

                // Verify reconstruction using the matrix API
                var reconstructedMatrix = result.ReconstructOriginal(result.Canonical).ToDenseMatrix();
                var error = (matrix - reconstructedMatrix).L2Norm();
                var isAccurate = error < Tolerance;

                Console.WriteLine($"\nReconstruction error (Frobenius): {error:E}");
                Console.WriteLine($"Matrix decomposition test: {(isAccurate ? "PASSED" : "FAILED")}\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Matrix decomposition test: FAILED - {ex.Message}\n");
            }
        }

        /// <summary>
        /// Test geometric interpretation of results
        /// </summary>
        public void TestGeometricInterpretation()
        {
            Console.WriteLine("--- Testing Geometric Interpretation ---");
            
            var framework = new SparseSkewSymmetricMatrixSchurReduction(4);
            
            // Create bivector representing two rotations
            var composer = _processor.CreateBivectorComposer();
            composer.SetBivectorTerm(0, 1, Math.PI/4);  // 45° rotation in xy-plane
            composer.SetBivectorTerm(2, 3, Math.PI/6);  // 30° rotation in zw-plane
            
            var bivector = composer.GetBivector();
            
            Console.WriteLine("Bivector representing two plane rotations:");
            Console.WriteLine($"π/4 * e₀∧e₁ + π/6 * e₂∧e₃");
            Console.WriteLine($"Actual: {bivector}");

            var result = framework.Decompose(bivector);
            Console.WriteLine($"\nCanonical planes found: {result.Planes.Count}");
            foreach (var plane in result.Planes)
            {
                Console.WriteLine($"  Plane ({plane.RowIndex}, {plane.ColIndex}) with omega = {plane.Omega:F4}");
            }

            // Interpret as rotation frequencies
            Console.WriteLine("\nGeometric interpretation:");
            Console.WriteLine($"This bivector generates rotations with frequencies:");
            foreach (var plane in result.Planes)
            {
                var frequency = Math.Abs(plane.Omega);
                var angle = frequency * 180 / Math.PI;
                Console.WriteLine($"  Plane ({plane.RowIndex},{plane.ColIndex}): frequency = {frequency:F4} rad/unit, angle = {angle:F1}°");
            }
            
            Console.WriteLine("Geometric interpretation test: COMPLETED\n");
        }

        /// <summary>
        /// Validating matrix functions round-trips
        /// </summary>
        public void TestFunctions()
        {
            Console.WriteLine("--- Performance Measurement ---");
            var dims = new[] { 2, 3, 4, 5, 6, 7, 8, 9, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 };

            foreach (var dim in dims)
            {
                Console.WriteLine($"Validating matrix functions for dimension: {dim}");
                
                var framework = new SparseSkewSymmetricMatrixSchurReduction(dim)
                {
                    Options = { ThrowOnFailure = false }
                };

                for (var i = 0; i < 5; i++)
                {
                    var orthoMatrix = Random.Shared.GetMathNetRotationMatrix(dim);
                    var orthoMatrixLog = orthoMatrix.LogOfOrthogonal();

                    orthoMatrix.IsProperRotation().Should().BeTrue();
                    orthoMatrixLog.IsSkewSymmetric().Should().BeTrue();
                    (orthoMatrixLog.ExpOfMatrix() - orthoMatrix).L2Norm().Should().BeApproximately(0, 1e-9);                    
                    
                    var matrix = CreateSparseSkewSymmetricMatrix(dim);
                    var matrixExp = matrix.Exp();
                    var matrixSquare = matrix.Square();
                    var matrixPower5 = matrix.Power(5);

                    matrixExp.IsSquareOrthogonal(1e-9).Should().BeTrue();

                    (matrix.Exp() - matrix.ToDenseMatrix().ExpOfMatrix()).L2Norm().Should().BeApproximately(0, 1e-9);

                    (matrixExp.LogOfOrthogonal().ExpOfSkewSymmetric() - matrixExp).L2Norm().Should().BeApproximately(0, 1e-9);
                    //(matrixSquare.SquareRoot().SquareOfMatrix() - matrixSquare.ToSparseMatrix()).L2Norm().Should().BeApproximately(0, 1e-9);
                    (matrixSquare.ToSparseMatrix() - (matrix * matrix)).L2Norm().Should().BeApproximately(0, 1e-9);
                    (matrixPower5 - (matrix.ToSparseMatrix() * matrix.ToSparseMatrix() * matrix.ToSparseMatrix() * matrix.ToSparseMatrix() * matrix.ToSparseMatrix())).L2Norm().Should().BeApproximately(0, 1e-7);
                    (matrixPower5 - (matrixSquare.ToSparseMatrix() * matrixSquare.ToSparseMatrix() * matrix.ToSparseMatrix())).L2Norm().Should().BeApproximately(0, 1e-6);
                }
            }
            
            Console.WriteLine();
        }
        
        /// <summary>
        /// Performance measurement for various dimensions
        /// </summary>
        public void TestPerformance()
        {
            Console.WriteLine("--- Performance Measurement ---");
            var dims = new[] { 2, 3, 4, 5, 6, 7, 8, 9, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000 };

            foreach (var dim in dims)
            {
                var framework = new SparseSkewSymmetricMatrixSchurReduction(dim)
                {
                    Options = { ThrowOnFailure = false }
                };

                for (var i = 0; i < 5; i++)
                {
                    var bivector = CreateXGaFloat64Bivector(dim);
                    var clusteringIndex = bivector.GetClusteringIndex();

                    var stopwatch = Stopwatch.StartNew();
                    var result = framework.Decompose(bivector);
                    stopwatch.Stop();

                    var success = result.Success;
                    var usedFallback = result.UsedFallback;
                    var time = stopwatch.ElapsedMilliseconds;
                    var error = result.OffBlockError;
                    var sparsityFactor = bivector.Count / (dim * (dim - 1) / 2d);

                    Console.WriteLine($"Dim {dim,2:D}: Success={success,5}, Clustering Index={clusteringIndex,12:E5}, Used Fallback={usedFallback,5}, Time={time,6} ms, Off-block error={error,12:E5}");
                }
            }
            
            Console.WriteLine();
        }

        #region Helper Methods

        private static SparseSkewSymmetricMatrix CreateSparseSkewSymmetricMatrix(int dimension)
        {
            //var m = Random.Shared.GetMathNetRealSkewSymmetricDenseMatrix(dimension, -1, 1);
            //return SparseSkewSymmetricMatrix.FromMatrix(m);
            
            var n = dimension >> 1;
            var omegaValues = 
                Enumerable.Range(0, n).Select(v => 1d + v).ToList();

            if (dimension.IsOdd()) 
                omegaValues.Add(0);
            
            var maxTermCount = dimension * (dimension - 1) * 2;
            var minTermCount = int.Max(2, int.Min(20, maxTermCount / 8));
            
            return SparseSkewSymmetricMatrix.RandomFromEigenvalues(omegaValues, minTermCount);
        }
        
        private static XGaFloat64Bivector CreateXGaFloat64Bivector(int dimension)
        {
            var bivector = 
                CreateSparseSkewSymmetricMatrix(dimension).ToXGaBivector();
            
            // var maxTermCount = dimension * (dimension - 1) * 2;
            // var minTermCount = int.Max(2, int.Min(100, maxTermCount / 8));
            
            // Console.WriteLine($"Terms: [{minTermCount}, {maxTermCount}] => {2 * bivector.Count}");

            return bivector;
        }

        #endregion
    }

    /// <summary>
    /// Entry point for running tests
    /// </summary>
    public static class TestRunner
    {
        public static void MainTest()
        {
            var tests = new SparseSkewSymmetricMatrixSchurReductionValidations2();
            tests.ValidateAll();
            
            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }
    }
}