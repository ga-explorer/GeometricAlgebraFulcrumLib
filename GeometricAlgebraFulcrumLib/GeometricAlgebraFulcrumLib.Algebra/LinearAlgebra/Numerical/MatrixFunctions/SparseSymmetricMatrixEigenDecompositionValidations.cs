using System.Diagnostics;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions
{
    /// <summary>
    /// Comprehensive tests and validation for the Sparse Symmetric Matrix
    /// Eigenvalue Decomposition framework.
    /// </summary>
    public class SparseSymmetricMatrixEigenDecompositionValidations
    {
        private const double Tolerance = 1e-9;

        /// <summary>
        /// Run all comprehensive tests
        /// </summary>
        public void ValidateAll()
        {
            Console.WriteLine("=== Sparse Symmetric Matrix Eigen Decomposition Tests ===\n");

            TestConversionOperations();
            TestFullDecomposition2D();
            TestFullDecomposition4D();
            TestSymmetricMatrixDecomposition();
            TestGeometricInterpretation();
            TestPerformance();

            Console.WriteLine("=== All Tests Completed ===");
        }

        /// <summary>
        /// Test conversion operations between dense and sparse formats
        /// </summary>
        public void TestConversionOperations()
        {
            Console.WriteLine("--- Testing Conversion Operations ---");

            var matrix = (new double[,]
            {
                { 2, 1, 0 },
                { 1, 3, 1 },
                { 0, 1, 2 }
            }).ToMathNetDenseMatrix();

            Console.WriteLine("Original Matrix:");
            Console.WriteLine(matrix);

            // Convert to sparse and back
            var sparse = SparseSymmetricMatrix.FromMatrix(matrix);
            var reconstructed = sparse.ToDenseMatrix();

            Console.WriteLine($"\nSparse representation count: {sparse.Count}");

            Console.WriteLine("\nReconstructed Matrix:");
            Console.WriteLine(reconstructed);

            // Verify conversion accuracy
            var conversionError = (matrix - reconstructed).L2Norm();
            Console.WriteLine($"Conversion error: {conversionError:E}");
            Console.WriteLine($"Conversion test: {(conversionError < Tolerance ? "PASSED" : "FAILED")}\n");
        }

        /// <summary>
        /// Test full decomposition on a 2D case
        /// </summary>
        public void TestFullDecomposition2D()
        {
            Console.WriteLine("--- Testing Full 2D Decomposition ---");

            var framework = new SparseSymmetricMatrixEigenDecomposition(2);

            var matrix = (new double[,]
            {
                { 2, 1 },
                { 1, 2 }
            }).ToMathNetDenseMatrix();

            Console.WriteLine("Original 2D symmetric matrix:");
            Console.WriteLine(matrix);

            try
            {
                var stopwatch = Stopwatch.StartNew();
                var result = framework.Decompose(matrix);
                stopwatch.Stop();

                Console.WriteLine($"\nDecomposition time: {stopwatch.ElapsedMilliseconds} ms");
                Console.WriteLine($"Success: {result.Success}");
                Console.WriteLine($"Off-diagonal error: {result.OffDiagonalError:E}");
                Console.WriteLine($"Norm preservation error: {result.NormPreservationError:E}");

                // Verify reconstruction
                var reconstructed = result.ReconstructOriginal(result.Diagonal).ToDenseMatrix();
                var error = (matrix - reconstructed).L2Norm();
                var isAccurate = error < Tolerance;

                Console.WriteLine($"Reconstruction error (Frobenius): {error:E}");
                Console.WriteLine($"Eigenvalues found: {string.Join(", ", result.Eigenvalues.Select(e => e.Eigenvalue.ToString("F4")))}");
                Console.WriteLine($"2D decomposition test: {(isAccurate ? "PASSED" : "FAILED")}\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"2D decomposition test: FAILED - {ex.Message}\n");
            }
        }

        /// <summary>
        /// Test full decomposition on a 4D case with two independent orthogonal blocks
        /// </summary>
        public void TestFullDecomposition4D()
        {
            Console.WriteLine("--- Testing Full 4D Decomposition ---");

            var framework = new SparseSymmetricMatrixEigenDecomposition(4);

            var matrix = (new double[,]
            {
                { 4, 1, 0, 0 },
                { 1, 4, 0, 0 },
                { 0, 0, 2, 1 },
                { 0, 0, 1, 2 }
            }).ToMathNetDenseMatrix();

            Console.WriteLine("Original 4D symmetric matrix (two 2x2 blocks):");
            Console.WriteLine(matrix);

            try
            {
                var stopwatch = Stopwatch.StartNew();
                var result = framework.Decompose(matrix);
                stopwatch.Stop();

                Console.WriteLine($"\nDecomposition time: {stopwatch.ElapsedMilliseconds} ms");
                Console.WriteLine($"Success: {result.Success}");
                Console.WriteLine($"Off-diagonal error: {result.OffDiagonalError:E}");
                Console.WriteLine($"Norm preservation error: {result.NormPreservationError:E}");

                var reconstructed = result.ReconstructOriginal(result.Diagonal).ToDenseMatrix();
                var error = (matrix - reconstructed).L2Norm();
                var isAccurate = error < Tolerance;

                Console.WriteLine($"Reconstruction error (Frobenius): {error:E}");
                Console.WriteLine($"Eigenvalues found: {string.Join(", ", result.Eigenvalues.Select(e => e.Eigenvalue.ToString("F4")))}");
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
        public void TestSymmetricMatrixDecomposition()
        {
            Console.WriteLine("--- Testing Matrix Decomposition Interface ---");

            var framework = new SparseSymmetricMatrixEigenDecomposition(3);

            var matrix = (new double[,]
            {
                { 4, 1, 2 },
                { 1, 5, 3 },
                { 2, 3, 6 }
            }).ToMathNetDenseMatrix();

            Console.WriteLine("Original symmetric matrix:");
            Console.WriteLine(matrix);

            try
            {
                var stopwatch = Stopwatch.StartNew();
                var result = framework.Decompose(matrix);
                stopwatch.Stop();

                Console.WriteLine($"\nDecomposition time: {stopwatch.ElapsedMilliseconds} ms");
                Console.WriteLine($"Success: {result.Success}");
                Console.WriteLine($"Off-diagonal error: {result.OffDiagonalError:E}");
                Console.WriteLine($"Norm preservation error: {result.NormPreservationError:E}");

                // Convert diagonal back to matrix
                var diagonalMatrix = result.Diagonal.ToDenseMatrix();
                Console.WriteLine("\nDiagonal form matrix:");
                Console.WriteLine(diagonalMatrix);

                // Verify reconstruction using the matrix API
                var reconstructedMatrix = result.ReconstructOriginal(result.Diagonal).ToDenseMatrix();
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

            var framework = new SparseSymmetricMatrixEigenDecomposition(4);

            var matrix = (new[,]
            {
                { 2.0,  0.5,  0.0,  0.0 },
                { 0.5,  3.0,  0.0,  0.0 },
                { 0.0,  0.0,  1.5, -0.5 },
                { 0.0,  0.0, -0.5,  1.5 }
            }).ToMathNetDenseMatrix();

            Console.WriteLine("Symmetric matrix representing an anisotropic linear transformation:");
            Console.WriteLine(matrix);

            var result = framework.Decompose(matrix);
            Console.WriteLine($"\nEigenvalues found: {result.Eigenvalues.Count}");
            foreach (var (index, lambda) in result.Eigenvalues)
            {
                Console.WriteLine($"  Index {index}: Eigenvalue = {lambda:F4}");
            }

            // Interpret as stretching/compression factors
            Console.WriteLine("\nGeometric interpretation:");
            Console.WriteLine("This symmetric matrix defines stretching/compression along its principal axes:");
            foreach (var (index, lambda) in result.Eigenvalues)
            {
                var scalingFactor = lambda;
                var interpretation = scalingFactor > 1.0 ? "stretching" :
                                     scalingFactor > 0.0 ? "compression" :
                                     scalingFactor < 0.0 ? "reflection + scaling" : 
                                     "projection to zero";
                Console.WriteLine($"  Axis {index}: scaling factor = {scalingFactor:F4} ({interpretation})");
            }

            Console.WriteLine("Geometric interpretation test: COMPLETED\n");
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
                var framework = new SparseSymmetricMatrixEigenDecomposition(dim)
                {
                    Options = { ThrowOnFailure = false }
                };

                for (var i = 0; i < 5; i++)
                {
                    var matrix = CreateRandomSparseSymmetricMatrix(dim);
                    var clusteringIndex = matrix.GetClusteringIndex();

                    var stopwatch = Stopwatch.StartNew();
                    var result = framework.Decompose(matrix);
                    stopwatch.Stop();

                    var success = result.Success;
                    var usedFallback = result.UsedFallback;
                    var time = stopwatch.ElapsedMilliseconds;
                    var error = result.OffDiagonalError;
                    var sparsityFactor = matrix.SparsityFactor;

                    Console.WriteLine($"Dim {dim,3:D}: Success={success,5}, Clustering={clusteringIndex,8:E3}, Fallback={usedFallback,5}, Time={time,6} ms, Error={error,10:E3}, Sparsity={sparsityFactor:F2}");
                }
            }
            Console.WriteLine();
            return;

            SparseSymmetricMatrix CreateRandomSparseSymmetricMatrix(int dimension)
            {
                var eigenValues = Enumerable.Range(0, dimension).Select(v => 1d + v).ToList();

                // Heuristic for rotation count based on target density
                var maxTerms = dimension * (dimension + 1) / 2;
                var minTerms = int.Max(2, int.Min(100, maxTerms / 8));

                var matrix = SparseSymmetricMatrix.RandomFromEigenvalues(
                    eigenValues,
                    minTerms
                );

                return matrix;
            }
        }
    }
}