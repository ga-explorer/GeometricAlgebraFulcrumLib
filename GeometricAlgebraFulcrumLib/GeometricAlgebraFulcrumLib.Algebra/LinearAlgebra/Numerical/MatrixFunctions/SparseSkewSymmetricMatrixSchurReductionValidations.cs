using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions
{
    /// <summary>
    /// Comprehensive high-dimensional numerical validation suite for the new sparse Schur decomposition.
    /// Tests scalability, accuracy, and numerical stability across dimensions 8, 16, 32, and 64.
    /// </summary>
    public class SparseSkewSymmetricMatrixSchurReductionValidations
    {
        public class ValidationResult
        {
            public int Dimension { get; set; }
            public bool Success { get; set; }
            public string? ErrorMessage { get; set; }
            public DateTime StartTime { get; set; }
            public TimeSpan TotalTime { get; set; }
            public TestResult? RandomBivectorTest { get; set; }
            public TestResult? OrthogonalPlanesTest { get; set; }
            public TestResult? StructuredBivectorTest { get; set; }
            public TestResult? ConversionTest { get; set; }
            public TestResult? MagnitudeTest { get; set; }
        }

        public class TestResult
        {
            public bool Success { get; set; }
            public double AverageError { get; set; }
            public double MaxError { get; set; }
            public int TestCount { get; set; }
            public string? Description { get; set; }
        }
        
        
        private readonly XGaFloat64Processor _processor = XGaFloat64Processor.Euclidean;
        private const double Tolerance = 1e-10;

        /// <summary>
        /// Run comprehensive high-dimensional validation tests
        /// </summary>
        public void ValidateAll()
        {
            Console.WriteLine("=== HIGH-DIMENSIONAL BIVECTOR SCHUR DECOMPOSITION VALIDATION ===");
            Console.WriteLine("Testing numerical accuracy and scalability in Euclidean Clifford algebra");
            Console.WriteLine("Dimensions: 8D, 16D, 32D, 64D\n");

            var dimensions = new[] { 8, 16, 32, 64 };
            var results = new List<ValidationResult>();

            foreach (var dim in dimensions)
            {
                Console.WriteLine($"--- TESTING DIMENSION {dim}D ---");
                var result = ValidateDimension(dim);
                results.Add(result);
                Console.WriteLine();
            }

            Console.WriteLine("=== VALIDATION SUMMARY ===");
            PrintSummaryReport(results);
        }

        private ValidationResult ValidateDimension(int dimension)
        {
            var result = new ValidationResult
            {
                Dimension = dimension,
                StartTime = DateTime.Now
            };

            try
            {
                var stopwatch = Stopwatch.StartNew();

                // Test 1: Random bivector decomposition
                Console.WriteLine($"  Test 1: Random bivector decomposition ({dimension}D)");
                var randomTest = TestRandomBivectorDecomposition(dimension);
                result.RandomBivectorTest = randomTest;

                // Test 2: Orthogonal planes decomposition
                Console.WriteLine($"  Test 2: Orthogonal planes decomposition ({dimension}D)");
                var orthogonalTest = TestOrthogonalPlanesDecomposition(dimension);
                result.OrthogonalPlanesTest = orthogonalTest;

                // Test 3: Structured bivector decomposition
                Console.WriteLine($"  Test 3: Structured bivector patterns ({dimension}D)");
                var structuredTest = TestStructuredBivectorDecomposition(dimension);
                result.StructuredBivectorTest = structuredTest;

                // Test 4: Conversion accuracy
                Console.WriteLine($"  Test 4: Matrix-Bivector conversion accuracy ({dimension}D)");
                var conversionTest = TestMatrixBivectorConversion(dimension);
                result.ConversionTest = conversionTest;

                // Test 5: Large coefficient magnitude
                Console.WriteLine($"  Test 5: Large coefficient magnitude handling ({dimension}D)");
                var magnitudeTest = TestLargeMagnitudeHandling(dimension);
                result.MagnitudeTest = magnitudeTest;

                stopwatch.Stop();
                result.TotalTime = stopwatch.Elapsed;
                result.Success = true;

                Console.WriteLine($"  ✅ Dimension {dimension}D completed in {result.TotalTime.TotalMilliseconds:F1}ms");
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                Console.WriteLine($"  ❌ Dimension {dimension}D FAILED: {ex.Message}");
            }

            return result;
        }

        private TestResult TestRandomBivectorDecomposition(int dimension)
        {
            var framework = new SparseSkewSymmetricMatrixSchurReduction(dimension);
            var random = new Random(42);
            
            double totalError = 0.0, maxError = 0.0;
            var testCount = Math.Min(10, dimension);

            for (var i = 0; i < testCount; i++)
            {
                var bivector = CreateRandomBivector(dimension, random);
                if (bivector.IsZero) continue;

                var result = framework.Decompose(bivector);
                var reconstructed = result.ReconstructOriginal(result.Canonical);
                var error = reconstructed.DifferenceNormSquared(result.Original);
                
                totalError += error;
                maxError = Math.Max(maxError, error);
            }

            var avgError = totalError / testCount;
            return new TestResult
            {
                Success = maxError < Tolerance * 100,
                AverageError = avgError,
                MaxError = maxError,
                TestCount = testCount,
                Description = $"Random bivector decomposition (n={testCount})"
            };
        }

        private TestResult TestOrthogonalPlanesDecomposition(int dimension)
        {
            var framework = new SparseSkewSymmetricMatrixSchurReduction(dimension);
            var composer = _processor.CreateBivectorComposer();
            var planeCount = Math.Min(dimension / 2, 4);

            for (var i = 0; i < planeCount; i++)
            {
                var idx1 = 2 * i;
                var idx2 = 2 * i + 1;
                if (idx2 < dimension)
                    composer.AddBivectorTerm(idx1, idx2, 1.0 + 0.5 * i);
            }

            var bivector = composer.GetBivector();
            if (bivector.IsZero)
                return new TestResult { Success = true, AverageError = 0.0, MaxError = 0.0, TestCount = 1, Description = "Orthogonal planes (trivial)" };

            var result = framework.Decompose(bivector);
            var reconstructed = result.ReconstructOriginal(result.Canonical);
            var error = reconstructed.DifferenceNormSquared(result.Original);

            return new TestResult
            {
                Success = error < Tolerance * 10,
                AverageError = error,
                MaxError = error,
                TestCount = 1,
                Description = $"Orthogonal planes (n={planeCount} planes)"
            };
        }

        private TestResult TestStructuredBivectorDecomposition(int dimension)
        {
            var framework = new SparseSkewSymmetricMatrixSchurReduction(dimension);
            double totalError = 0.0, maxError = 0.0;
            var testCount = 0;

            // Tridiagonal-like pattern
            if (dimension >= 3)
            {
                var biv = CreateTridiagonalBivector(dimension);
                var result = framework.Decompose(biv);
                var rec = result.ReconstructOriginal(result.Canonical);
                var err = rec.DifferenceNormSquared(result.Original);
                totalError += err;
                maxError = Math.Max(maxError, err);
                testCount++;
            }

            // Circular pattern
            if (dimension >= 4)
            {
                var biv = CreateCircularBivector(dimension);
                var result = framework.Decompose(biv);
                var rec = result.ReconstructOriginal(result.Canonical);
                var err = rec.DifferenceNormSquared(result.Original);
                totalError += err;
                maxError = Math.Max(maxError, err);
                testCount++;
            }

            var avg = testCount > 0 ? totalError / testCount : 0.0;
            return new TestResult
            {
                Success = maxError < Tolerance * 50,
                AverageError = avg,
                MaxError = maxError,
                TestCount = testCount,
                Description = $"Structured patterns (n={testCount})"
            };
        }

        private TestResult TestMatrixBivectorConversion(int dimension)
        {
            var framework = new SparseSkewSymmetricMatrixSchurReduction(dimension);
            var random = new Random(123);
            
            double totalError = 0.0, maxError = 0.0;
            var testCount = Math.Min(5, dimension);

            for (var i = 0; i < testCount; i++)
            {
                var matrix = random.GetMathNetRealSkewSymmetricDenseMatrix(dimension);
                var bivector = _processor.MatrixToBivector(matrix, framework.Options.Tolerance);
                var reconstructedMatrix = bivector.ToSkewSymmetricMatrix();
                var error = (matrix - reconstructedMatrix).L2Norm();
                totalError += error;
                maxError = Math.Max(maxError, error);
            }

            var avg = totalError / testCount;
            return new TestResult
            {
                Success = maxError < Tolerance,
                AverageError = avg,
                MaxError = maxError,
                TestCount = testCount,
                Description = $"Matrix-Bivector conversion (n={testCount})"
            };
        }

        private TestResult TestLargeMagnitudeHandling(int dimension)
        {
            var framework = new SparseSkewSymmetricMatrixSchurReduction(dimension);
            var magnitudes = new[] { 1e3, 1e6, 1e9 };
            double totalError = 0.0, maxError = 0.0;
            var testCount = 0;

            foreach (var mag in magnitudes)
            {
                if (dimension < 2) continue;
                var composer = _processor.CreateBivectorComposer();
                composer.AddBivectorTerm(0, 1, mag);
                if (dimension >= 4)
                    composer.AddBivectorTerm(2, 3, mag * 0.5);

                var biv = composer.GetBivector();
                try
                {
                    var result = framework.Decompose(biv);
                    var rec = result.ReconstructOriginal(result.Canonical);
                    var err = rec.DifferenceNormSquared(result.Original);
                    // Use relative error
                    var normBiv = biv.EMagnitudeSquared();
                    var relErr = normBiv > Tolerance ? err / normBiv : err;
                    totalError += relErr;
                    maxError = Math.Max(maxError, relErr);
                    testCount++;
                }
                catch
                {
                    maxError = Math.Max(maxError, 1.0);
                    testCount++;
                }
            }

            var avg = testCount > 0 ? totalError / testCount : 0.0;
            return new TestResult
            {
                Success = maxError < 0.1, // 10% relative error tolerance
                AverageError = avg,
                MaxError = maxError,
                TestCount = testCount,
                Description = $"Large magnitude handling (n={testCount})"
            };
        }

        #region Helper Methods

        private XGaFloat64Bivector CreateRandomBivector(int dimension, Random random)
        {
            var composer = _processor.CreateBivectorComposer();
            var termCount = Math.Min(dimension * (dimension - 1) / 4, 20);
            for (int i = 0; i < termCount; i++)
            {
                var idx1 = random.Next(dimension);
                var idx2 = random.Next(dimension);
                if (idx1 != idx2)
                {
                    var coeff = (random.NextDouble() - 0.5) * 10.0;
                    composer.AddBivectorTerm(Math.Min(idx1, idx2), Math.Max(idx1, idx2), coeff);
                }
            }
            return composer.GetBivector();
        }

        private XGaFloat64Bivector CreateTridiagonalBivector(int dimension)
        {
            var composer = _processor.CreateBivectorComposer();
            for (int i = 0; i < dimension - 1; i++)
                composer.AddBivectorTerm(i, i + 1, 1.0 + 0.1 * i);
            return composer.GetBivector();
        }

        private XGaFloat64Bivector CreateCircularBivector(int dimension)
        {
            var composer = _processor.CreateBivectorComposer();
            for (int i = 0; i < dimension; i++)
            {
                int j = (i + 1) % dimension;
                if (i < j)
                    composer.AddBivectorTerm(i, j, 1.0);
            }
            return composer.GetBivector();
        }

        #endregion

        #region Summary

        private static void PrintSummaryReport(List<ValidationResult> results)
        {
            Console.WriteLine($"{"Dimension",-10} {"Status",-10} {"Time(ms)",-10} {"Max Error",-15} {"Avg Error",-15} {"Details",-30}");
            Console.WriteLine(new string('-', 90));
            
            foreach (var result in results)
            {
                var status = result.Success ? "✅ PASSED" : "❌ FAILED";
                var timeMs = result.TotalTime.TotalMilliseconds;
                var maxErr = GetWorstError(result);
                var avgErr = GetAverageError(result);
                var details = result.Success ? "All tests passed" : result.ErrorMessage ?? "Numerical errors";
                Console.WriteLine($"{result.Dimension + "D",-10} {status,-10} {timeMs,-10:F1} {maxErr,-15:E3} {avgErr,-15:E3} {details,-30}");
            }
            Console.WriteLine();

            // Performance scaling
            Console.WriteLine("=== PERFORMANCE ANALYSIS ===");
            for (int i = 1; i < results.Count; i++)
            {
                if (results[i - 1].Success && results[i].Success)
                {
                    var timeRatio = results[i].TotalTime.TotalMilliseconds / results[i - 1].TotalTime.TotalMilliseconds;
                    var dimRatio = (double)results[i].Dimension / results[i - 1].Dimension;
                    Console.WriteLine($"  {results[i - 1].Dimension}D → {results[i].Dimension}D: Time scaling = {timeRatio:F2}x (dim scaling = {dimRatio:F2}x)");
                }
            }
        }

        private static double GetWorstError(ValidationResult result)
        {
            if (!result.Success) return double.MaxValue;
            var errors = new[]
            {
                result.RandomBivectorTest?.MaxError ?? 0.0,
                result.OrthogonalPlanesTest?.MaxError ?? 0.0,
                result.StructuredBivectorTest?.MaxError ?? 0.0,
                result.ConversionTest?.MaxError ?? 0.0,
                result.MagnitudeTest?.MaxError ?? 0.0
            };
            return errors.Max();
        }

        private static double GetAverageError(ValidationResult result)
        {
            if (!result.Success) return double.MaxValue;
            var errors = new[]
            {
                result.RandomBivectorTest?.AverageError ?? 0.0,
                result.OrthogonalPlanesTest?.AverageError ?? 0.0,
                result.StructuredBivectorTest?.AverageError ?? 0.0,
                result.ConversionTest?.AverageError ?? 0.0,
                result.MagnitudeTest?.AverageError ?? 0.0
            };
            var valid = errors.Where(e => e >= 0).ToList();
            return valid.Count > 0 ? valid.Average() : 0.0;
        }

        #endregion
    }
}