using System.Diagnostics;
using FluentAssertions;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions
{
    using RealMatrix = Matrix<double>;

    /// <summary>
    /// Validates the numerical stability and mathematical correctness of
    /// Padé-based matrix functions (Exp, Log, Sqrt) across varying dimensions.
    /// </summary>
    public class PadeMatrixFunctionsValidator(int minDim = 2, int maxDim = 100, int step = 5)
    {
        private readonly int _minDim = Math.Max(2, minDim);
        private readonly double _baseTolerance = 1e-7;

        // Optional: use a fixed PadeConfig or let each test decide.
        private readonly PadeMatrixFunctions.PadeConfig _defaultConfig = new()
        {
            MaxDegree = 13,
            Tolerance = 1e-14,
            MaxScalingIterations = 100,
            EnablePreprocessing = false // usually off for general matrices
        };

        /// <summary>
        /// Executes all Padé function validations across the configured dimension range.
        /// Throws FluentAssertion exceptions immediately upon violation.
        /// </summary>
        public void RunAllValidations()
        {
            Console.Clear();
            Console.WriteLine($"Starting Padé Matrix Function Validation ({_minDim} to {maxDim} dimensions)...");
            var sw = Stopwatch.StartNew();

            for (int n = _minDim; n <= maxDim; n += step)
            {
                Console.WriteLine($"Validating Dimension: {n}x{n}");

                // Run a few random trials per dimension
                for (int trial = 0; trial < 100; trial++)
                {
                    // ValidateExpIdentity(n);
                    // ValidateExpInverse(n);
                    ValidateLogExpInverse(n);
                    ValidateExpLogInverse(n);
                    // ValidateSqrtSquare(n);
                    // ValidateSqrtOfSqrt(n);
                    // ValidateSymmetricExp(n);
                    // ValidateSkewSymmetricExp(n);
                    
                    // Optional cross-check with Schur (if available)
                    // ValidateAgainstSchur(n);
                }
            }

            sw.Stop();
            Console.WriteLine($"Validation completed successfully in {sw.ElapsedMilliseconds} ms.");
        }

        // ------------------------------------------------------------------
        // Individual test methods
        // ------------------------------------------------------------------

        private void ValidateExpIdentity(int n)
        {
            // Exp(0) = I
            var zero = DenseMatrix.Create(n, n, 0d);
            var result = zero.ExpViaPade(_defaultConfig);
            var I = DenseMatrix.CreateIdentity(n);
            var error = (result.Result - I).InfinityNorm();
            error.Should().BeLessThan(GetTolerance(n),
                $"Exp(0) should be identity for size {n}x{n}");
        }

        private void ValidateExpInverse(int n)
        {
            // Exp(A) * Exp(-A) = I for small A
            var A = GenerateRandomMatrix(n, scale: 0.3);
            var expA = A.ExpViaPade(_defaultConfig).Result;
            var expNegA = (-A).ExpViaPade(_defaultConfig).Result;
            var product = expA * expNegA;
            var I = DenseMatrix.CreateIdentity(n);
            var error = (product - I).InfinityNorm();
            error.Should().BeLessThan(GetTolerance(n),
                $"Exp(A) * Exp(-A) should be I for size {n}x{n}");
        }

        private void ValidateLogExpInverse(int n)
        {
            // Log(Exp(A)) = A for A with small norm (no branch cut issues)
            var A = GenerateRandomMatrix(n, scale: 0.2);
            var expA = A.ExpViaPade(_defaultConfig).Result;
            var logExpA = expA.LogViaPade(_defaultConfig).Result;
            var error = (A - logExpA).InfinityNorm();
    
            // Inverse operations accumulate floating point errors; relax tolerance slightly.
            error.Should().BeLessThan(GetTolerance(n) * 10,
                $"Log(Exp(A)) should recover A for size {n}x{n}");
        }

        private void ValidateExpLogInverse(int n)
        {
            // Exp(Log(A)) = A for positive definite A
            var A = GeneratePositiveDefiniteMatrix(n, scale: 1.0);
            var logA = A.LogViaPade(_defaultConfig).Result;
            var expLogA = logA.ExpViaPade(_defaultConfig).Result;
            var error = (A - expLogA).InfinityNorm();
    
            // Inverse operations accumulate floating point errors; relax tolerance slightly.
            error.Should().BeLessThan(GetTolerance(n) * 10,
                $"Exp(Log(A)) should recover A for positive definite matrix size {n}x{n}");
        }

        private void ValidateSqrtSquare(int n)
        {
            // Sqrt(A)^2 = A for positive definite A
            var A = GeneratePositiveDefiniteMatrix(n, scale: 1.0);
            var sqrtA = A.SqrtViaPade(_defaultConfig).Result;
            var square = sqrtA * sqrtA;
            var error = (A - square).InfinityNorm();
            error.Should().BeLessThan(GetTolerance(n),
                $"Sqrt(A)^2 should equal A for size {n}x{n}");
        }

        private void ValidateSqrtOfSqrt(int n)
        {
            // Sqrt(Sqrt(A))^4 = A (i.e., fourth root)
            var A = GeneratePositiveDefiniteMatrix(n, scale: 1.0);
            var sqrtA = A.SqrtViaPade(_defaultConfig).Result;
            var sqrtSqrtA = sqrtA.SqrtViaPade(_defaultConfig).Result;
            var fourth = sqrtSqrtA * sqrtSqrtA * sqrtSqrtA * sqrtSqrtA;
            var error = (A - fourth).InfinityNorm();
            error.Should().BeLessThan(GetTolerance(n) * 5, // allow slightly larger due to multiple ops
                $"Sqrt(Sqrt(A))^4 should equal A for size {n}x{n}");
        }

        private void ValidateSymmetricExp(int n)
        {
            // For symmetric A, Exp(A) should be symmetric (and positive definite)
            var S = GenerateSymmetricMatrix(n, scale: 0.5);
            var expS = S.ExpViaPade(_defaultConfig).Result;
            AssertIsSymmetric(expS, n);
        }

        private void ValidateSkewSymmetricExp(int n)
        {
            // For skew-symmetric W, Exp(W) should be orthogonal
            var W = GenerateSkewSymmetricMatrix(n, scale: Math.PI / 4.0);
            var expW = W.ExpViaPade(_defaultConfig).Result;
            AssertIsOrthogonal(expW, n);
        }

        // ------------------------------------------------------------------
        // Optional: cross-check with Schur-based functions (if available)
        // ------------------------------------------------------------------
        /*
        private void ValidateAgainstSchur(int n)
        {
            var A = GenerateRandomMatrix(n, scale: 0.5);
            var padeExp = A.ExpViaPade(_defaultConfig).Result;
            var schurExp = A.Exp(); // assuming Schur-based Exp extension exists
            var error = (padeExp - schurExp).InfinityNorm();
            error.Should().BeLessThan(GetTolerance(n) * 10,
                $"Padé Exp should match Schur Exp for size {n}x{n}");
        }
        */

        // ------------------------------------------------------------------
        // Assertion helpers
        // ------------------------------------------------------------------

        private void AssertIsSymmetric(RealMatrix M, int n)
        {
            var diff = (M - M.Transpose()).InfinityNorm();
            diff.Should().BeLessThan(GetTolerance(n),
                $"Matrix should be symmetric (size {n}x{n})");
        }

        private void AssertIsOrthogonal(RealMatrix M, int n)
        {
            var I = DenseMatrix.CreateIdentity(n);
            var product = M * M.Transpose();
            var diff = (product - I).InfinityNorm();
            diff.Should().BeLessThan(GetTolerance(n),
                $"Matrix should be orthogonal (size {n}x{n})");
        }

        private double GetTolerance(int dimension)
        {
            // Scale tolerance linearly with matrix dimension to account for floating-point accumulation
            return _baseTolerance * Math.Max(1.0, dimension / 10.0);
        }

        // ------------------------------------------------------------------
        // Matrix generators (reused from SchurMatrixFunctionsValidator)
        // ------------------------------------------------------------------

        private RealMatrix GenerateRandomMatrix(int n, double scale = 1.0)
        {
            var normalDist = new Normal(0.0, 1.0);
            var matrix = DenseMatrix.CreateRandom(n, n, normalDist);
            // Scale spectral radius to avoid instability for Log/Exp
            double spectralScale = 2.0 / Math.Max(1.0, Math.Sqrt(n));
            return matrix * (scale * spectralScale);
        }

        private RealMatrix GenerateSymmetricMatrix(int n, double scale = 1.0)
        {
            var M = GenerateRandomMatrix(n, scale);
            return 0.5 * (M + M.Transpose());
        }

        private RealMatrix GenerateSkewSymmetricMatrix(int n, double scale = 1.0)
        {
            var M = GenerateRandomMatrix(n, scale);
            return 0.5 * (M - M.Transpose());
        }

        private RealMatrix GeneratePositiveDefiniteMatrix(int n, double scale = 1.0)
        {
            // Build Q * D * Q^T with positive diagonal D
            var Q = GenerateSkewSymmetricMatrix(n, scale: 1.0).ExpOfMatrix(); // orthogonal
            var D = DenseMatrix.CreateIdentity(n);
            var rand = new Random(42);
            for (int i = 0; i < n; i++)
                D[i, i] = rand.NextDouble() * 5.0 + 0.1;
            var A = Q * D * Q.Transpose();
            // Scale to keep norm moderate
            double norm = A.InfinityNorm();
            if (norm > 1.0) A /= norm;
            return A;
        }
    }
}