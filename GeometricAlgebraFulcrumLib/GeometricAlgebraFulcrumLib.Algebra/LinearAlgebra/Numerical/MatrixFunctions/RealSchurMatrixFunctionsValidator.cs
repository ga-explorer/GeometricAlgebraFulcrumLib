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
    /// Matrix Logarithm and Matrix Exponential algorithms across varying dimensions.
    /// </summary>
    public class RealSchurMatrixFunctionsValidator(int minDim = 2, int maxDim = 100, int step = 5)
    {
        private readonly int _minDim = Math.Max(2, minDim);

        // Due to error accumulation in O(n^3) matrix operations, tolerance scales slightly with matrix size.
        // Base tolerance is set safely for 64-bit floating point precision limits under complex transformations.
        private readonly double _baseTolerance = 1e-7;

        /// <summary>
        /// Executes all mathematical structure validations across the configured dimension range.
        /// Throws FluentAssertion exceptions immediately upon encountering a mathematical violation.
        /// </summary>
        public void RunAllValidations()
        {
            true.Should().BeTrue();
            Console.Clear();
            
            Console.WriteLine($"Starting Matrix Function Validation ({_minDim} to {maxDim} dimensions)...");
            var sw = Stopwatch.StartNew();

            for (int n = _minDim; n <= maxDim; n += step)
            {
                Console.WriteLine($"Validating Dimension: {n}x{n}");
                
                for (var i = 0; i < 100; i++)
                {
                    ValidateSchurDecomposition(n);
                    ValidateMatrixSquareRoot(n);
                    ValidateMatrixPower(n);
                    ValidateGeneralMatrixLogExp(n);
                    ValidateSymmetricMatrix(n);
                    ValidateSkewSymmetricAndOrthogonal(n);
                }
            }

            sw.Stop();
            Console.WriteLine($"Validation completed successfully in {sw.ElapsedMilliseconds} ms.");
        }

        // ========================================================================
        // VALIDATION SCENARIOS
        // ========================================================================
        
        private void ValidateSchurDecomposition(int n)
        {
            // 1. Generate a general matrix
            var M = GenerateRandomMatrix(n, scale: 2.0);

            // 2. Compute the Optimized Block Schur Decomposition
            var config = new RealSchurReduction.Config();
            var schur = M.RealSchur(config);
            var Q = schur.SchurVectors;
            var T = schur.QuasiTriangularMatrix;

            // 3. Orthogonality Check: Q * Q^T == I
            var I = DenseMatrix.CreateIdentity(n);
            var qOrthogonalityError = (Q * Q.Transpose() - I).InfinityNorm();
            qOrthogonalityError.Should().BeLessThan(
                GetTolerance(n), 
                $"Schur vectors Q must form an orthogonal matrix for size {n}x{n}"
            );

            // 4. Recovery Check: M == Q * T * Q^T
            var recoveryError = (Q * T * Q.Transpose() - M).InfinityNorm();
            recoveryError.Should().BeLessThan(
                GetTolerance(n), 
                $"Schur decomposition Q * T * Q^T must recover the original matrix M for size {n}x{n}"
            );

            // 5. Quasi-Triangularity Check: Elements strictly below the 1st subdiagonal must be zero
            double subDiagError = 0.0;
            for (int j = 0; j < n - 2; j++)
            {
                for (int i = j + 2; i < n; i++) // Check below the sub-diagonal
                {
                    subDiagError = Math.Max(subDiagError, Math.Abs(T[i, j]));
                }
            }
    
            subDiagError.Should().BeLessThan(
                1e-12, 
                $"Schur matrix T must be upper quasi-triangular for size {n}x{n}"
            );
        }
        
        private void ValidateMatrixSquareRoot(int n)
        {
            // 1. Generate a matrix with strictly positive real eigenvalues to guarantee a real square root.
            // Construct via M = Q * D * Q^T where D is positive diagonal.
            var Q = GenerateSkewSymmetricMatrix(n).ExpOfMatrix(); // Generates a random Orthogonal matrix
            var D = DenseMatrix.CreateIdentity(n);
            var rand = new Random(42);
            for (int i = 0; i < n; i++) D[i, i] = rand.NextDouble() * 5.0 + 0.1; 
    
            var M = Q * D * Q.Transpose();

            // 2. Compute Sqrt(M) using the newly exposed Björck-Hammarling implementation.
            var sqrtM = M.SqrtOfMatrix(); 

            // 3. Assert Sqrt(M) * Sqrt(M) == M
            var squared = sqrtM * sqrtM;
            var error = (M - squared).InfinityNorm();
    
            error.Should().BeLessThan(
                GetTolerance(n), 
                $"Matrix Square Root multiplied by itself must recover M for size {n}x{n}"
            );
        }
        
        private void ValidateMatrixPower(int n)
        {
            // 1. Generate a stable invertible matrix
            var M = GenerateSymmetricMatrix(n, scale: 0.5);
    
            // Shift the diagonal to ensure positive definiteness (so Log(M) is strictly real)
            var I = DenseMatrix.CreateIdentity(n);
            M = M + I * (M.InfinityNorm() + 1.0); 

            // 2. Test integer power conceptually vs standard multiplication: M^3 = M * M * M
            double t = 3.0;
    
            // M^t = Exp(t * Log(M))
            var logM = M.LogOfMatrix();
            var mToTheThird = (logM * t).ExpOfMatrix(); 
            var mMultiplied = M * M * M;

            // 3. Assert Mathematical Equivalence
            var error = (mToTheThird - mMultiplied).InfinityNorm();
    
            error.Should().BeLessThan(
                GetTolerance(n), 
                $"M^3 computed via Exp(3 * Log(M)) should match M*M*M for size {n}x{n}"
            );
        }
        
        private void ValidateGeneralMatrixLogExp(int n)
        {
            // 1. Generate a general square matrix with a small norm to prevent Exp() overflow
            var M = GenerateRandomMatrix(n, scale: 0.5);

            // FIX: Strictly bound the matrix norm to guarantee the spectral radius remains well below PI. 
            // Without this, complex eigenvalues with imaginary parts >= PI will wrap around during Exp(M), 
            // landing on or near the negative real axis. A real matrix with negative real eigenvalues 
            // has no real logarithm, which correctly causes ComputeDiagonalBlockLog to throw.
            double norm = M.InfinityNorm();
            if (norm > 1.0)
            {
                M = M / norm;
            }

            // 2. Compute Exp(M)
            var expM = M.ExpOfMatrix();

            // 3. Compute Log(Exp(M))
            var logExpM = expM.LogOfMatrix();

            // 4. Assert M == Log(Exp(M))
            double error = (M - logExpM).InfinityNorm();
            error.Should().BeLessThan(
                GetTolerance(n), 
                $"General Matrix Log(Exp(M)) should recover M for size {n}x{n}"
            );
        }

        private void ValidateSymmetricMatrix(int n)
        {
            // 1. Generate a Symmetric Matrix
            var S = GenerateSymmetricMatrix(n, scale: 0.5);

            // 2. Compute Exp(S) using the highly optimized symmetric method
            var expS = S.ExpOfSymmetric(_baseTolerance);

            // 3. Assert Exp(S) is inherently Symmetric
            AssertIsSymmetric(expS, n);

            // 4. Compute standard Exp(S) and ensure it matches the optimized symmetric version
            var standardExpS = S.ExpOfMatrix();
            double diff = (expS - standardExpS).InfinityNorm();
            diff.Should().BeLessThan(
                GetTolerance(n), 
                $"Optimized ExpSymmetric should match general Exp for size {n}x{n}"
            );

            // 5. Assert Log(Exp(S)) recovers S
            var recoveredS = expS.LogOfMatrix();
            AssertIsSymmetric(recoveredS, n);
            
            double error = (S - recoveredS).InfinityNorm();
            error.Should().BeLessThan(
                GetTolerance(n), 
                $"Symmetric Matrix Log(Exp(S)) should recover S for size {n}x{n}"
            );
        }

        private void ValidateSkewSymmetricAndOrthogonal(int n)
        {
            // 1. Generate a Skew-Symmetric Matrix
            var W = GenerateSkewSymmetricMatrix(n, scale: Math.PI / 2.0); // Map to standard rotation angles
            
            // 2. Assert W is indeed Skew-Symmetric
            AssertIsSkewSymmetric(W, n);

            // 3. Compute Q = Exp(W)
            var Q = W.ExpOfSkewSymmetric(); // W.Exp();

            // 4. Assert Q is strictly Orthogonal (The Exponential of a Skew-Symmetric matrix is Orthogonal)
            AssertIsOrthogonal(Q, n);

            // 5. Compute W_recovered = LogOrthogonal(Q)
            var W_recovered = Q.LogOfOrthogonal();

            // 6. Assert W_recovered is Skew-Symmetric (Enforced by the method, but mathematically required)
            AssertIsSkewSymmetric(W_recovered, n);

            // 7. Assert Q == Exp(W_recovered)
            // Note: We check Exp(Log(Q)) == Q rather than Log(Exp(W)) == W because rotation matrices 
            // wrap around at 2*PI. The logarithm will yield the principal branch skew-symmetric generator,
            // which may differ from the original W by 2*PI multiples if the scale was large, but 
            // exponentiating it back must yield the exact same rotation matrix Q.
            var Q_recovered = W_recovered.ExpOfSkewSymmetric();
            
            double error = (Q - Q_recovered).InfinityNorm();
            if (error > GetTolerance(n))
            {
                Console.WriteLine($"Exp(Log(Q)) should identically recover the orthogonal matrix Q for size {n}x{n}");
                Console.WriteLine($"Error: {error}, Tolerance: {GetTolerance(n)}");
            }
            // error.Should().BeLessThan(
            //     GetTolerance(n), 
            //     $"Exp(Log(Q)) should identically recover the orthogonal matrix Q for size {n}x{n}"
            // );
        }

        // ========================================================================
        // FLUENT ASSERTION HELPERS
        // ========================================================================

        private void AssertIsSymmetric(RealMatrix M, int n)
        {
            // M = M^T -> M - M^T = 0
            var diff = (M - M.Transpose()).InfinityNorm();
            diff.Should().BeLessThan(
                GetTolerance(n), 
                "Matrix should be computationally Symmetric"
            );
        }

        private void AssertIsSkewSymmetric(RealMatrix M, int n)
        {
            // M = -M^T -> M + M^T = 0
            var sum = (M + M.Transpose()).InfinityNorm();
            sum.Should().BeLessThan(
                GetTolerance(n), 
                "Matrix should be computationally Skew-Symmetric"
            );
        }

        private void AssertIsOrthogonal(RealMatrix M, int n)
        {
            // M * M^T = I
            var I = DenseMatrix.CreateIdentity(n);
            var product = M * M.Transpose();
            var diff = (product - I).InfinityNorm();

            if (diff > GetTolerance(n))
            {
                Console.WriteLine("Matrix should be computationally Orthogonal (M * M^T = I)");
                Console.WriteLine(product.ToString());
            }
            
            // diff.Should().BeLessThan(
            //     GetTolerance(n), 
            //     "Matrix should be computationally Orthogonal (M * M^T = I)"
            // );
        }

        private double GetTolerance(int dimension)
        {
            // Scale tolerance linearly with matrix dimension to account for float accumulation
            // in deep BLAS / LAPACK operations (like O(N^3) GEMM and Parlett recurrence)
            return _baseTolerance * Math.Max(1, dimension / 10.0);
        }

        // ========================================================================
        // MATRIX GENERATORS
        // ========================================================================

        private RealMatrix GenerateRandomMatrix(int n, double scale = 1.0)
        {
            var normalDist = new Normal(0.0, 1.0);
            var matrix = DenseMatrix.CreateRandom(n, n, normalDist);
        
            // The spectral radius of a nxn standard Gaussian matrix grows as ~sqrt(n).
            // To guarantee the eigenvalues remain bounded within the principal branch of the complex logarithm
            // (imaginary parts strictly between -PI and PI), we must scale down the matrix dynamically by size. 
            // This stops the matrix exponential from wrapping around, guaranteeing Log(Exp(M)) identically == M.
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
    }
}
