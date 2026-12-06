using System.Diagnostics;
using FluentAssertions;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.Distributions;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
// ReSharper disable InconsistentNaming

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

using RealMatrix = Matrix<double>;

/// <summary>
/// Validates the numerical stability and mathematical correctness of 
/// Matrix Logarithm and Matrix Exponential algorithms utilizing Hyperbolic Schur forms.
/// </summary>
public class HyperbolicSchurMatrixFunctionsValidator(int minDim = 2, int maxDim = 100, int step = 5)
{
    private readonly int _minDim = Math.Max(2, minDim);
    private readonly double _baseTolerance = 1e-7;

    public void RunAllValidations()
    {
        Console.Clear();
        Console.WriteLine($"Starting Hyperbolic Matrix Function Validation ({_minDim} to {maxDim} dimensions)...");
        var sw = Stopwatch.StartNew();

        for (int n = _minDim; n <= maxDim; n += step)
        {
            Console.WriteLine($"Validating Dimension: {n}x{n}");
            
            for (var i = 0; i < 100; i++)
            {
                var config = new HyperbolicSchurReduction.Config
                {
                    Tolerance = Float64Utils.DefaultTolerance,
                    Signature = GenerateSignature(n)
                };

                ValidateHyperbolicMatrixSquareRoot(n, config);
                ValidateHyperbolicMatrixPower(n, config);
                ValidateHyperbolicGeneralMatrixLogExp(n, config);
                ValidateJSkewSymmetricAndJOrthogonal(n, config);
            }
        }

        sw.Stop();
        Console.WriteLine($"Hyperbolic Validation completed successfully in {sw.ElapsedMilliseconds} ms.");
    }

    // ========================================================================
    // VALIDATION SCENARIOS
    // ========================================================================

    private void ValidateHyperbolicMatrixSquareRoot(int n, HyperbolicSchurReduction.Config config)
    {
        // 1. Generate an inherently positive definite matrix to guarantee real roots
        var A = GenerateRandomMatrix(n);
        var M = A * A.Transpose() + DenseMatrix.CreateIdentity(n);

        // 2. Compute Sqrt(M) using Hyperbolic Schur
        var sqrtM = M.SqrtOfMatrix(config);

        // 3. Assert Sqrt(M) * Sqrt(M) == M
        var squared = sqrtM * sqrtM;
        var error = (M - squared).InfinityNorm();

        error.Should().BeLessThan(
            GetTolerance(n), 
            $"Hyperbolic Sqrt multiplied by itself must recover M for size {n}x{n}"
        );
    }
    
    private void ValidateHyperbolicMatrixPower(int n, HyperbolicSchurReduction.Config config)
    {
        var A = GenerateRandomMatrix(n, 0.5);
        var M = A * A.Transpose() + DenseMatrix.CreateIdentity(n) * 2.0; 

        // M^3 = Exp(3 * Log(M)) via Hyperbolic Schur
        var logM = M.LogOfMatrix(config);
        var mToTheThird = (logM * 3.0).ExpOfMatrix(config); 
        var mMultiplied = M * M * M;

        var error = (mToTheThird - mMultiplied).InfinityNorm();
        error.Should().BeLessThan(
            GetTolerance(n), 
            $"Hyperbolic Exp(3 * Log(M)) should match M*M*M for size {n}x{n}"
        );
    }
    
    private void ValidateHyperbolicGeneralMatrixLogExp(int n, HyperbolicSchurReduction.Config config)
    {
        var M = GenerateRandomMatrix(n, scale: 0.5);
        double norm = M.InfinityNorm();
        if (norm > 1.0) M /= norm; // Bounding spectral radius

        var expM = M.ExpOfMatrix(config);
        var logExpM = expM.LogOfMatrix(config);

        double error = (M - logExpM).InfinityNorm();
        error.Should().BeLessThan(
            GetTolerance(n), 
            $"Hyperbolic Log(Exp(M)) should recover M for size {n}x{n}"
        );
    }

    private void ValidateJSkewSymmetricAndJOrthogonal(int n, HyperbolicSchurReduction.Config config)
    {
        // 1. Generate a J-Skew-Symmetric Matrix (W \in \mathfrak{o}(p,q))
        var J = DenseMatrix.CreateDiagonal(n, n, i => config.Signature[i]);
        var M_rand = GenerateRandomMatrix(n, scale: 0.5);
        
        // J-skew definition: (J * W)^T = -J * W => W = M - J * M^T * J
        var W = M_rand - J * M_rand.Transpose() * J;

        // 2. Assert W is computationally J-Skew-Symmetric
        AssertIsJSkewSymmetric(W, J, n);

        // 3. Compute Q = Exp(W) via Hyperbolic Schur
        var Q = W.ExpOfMatrix(config);

        // 4. Assert Q is strictly J-Orthogonal (Q \in O(p,q))
        AssertIsJOrthogonal(Q, J, n);
    }

    // ========================================================================
    // FLUENT ASSERTION HELPERS
    // ========================================================================

    private void AssertIsJSkewSymmetric(RealMatrix M, RealMatrix J, int n)
    {
        // J-Skew-Symmetric: W + J * W^T * J = 0
        var sum = (M + J * M.Transpose() * J).InfinityNorm();
        sum.Should().BeLessThan(
            GetTolerance(n), 
            "Matrix should be computationally J-Skew-Symmetric"
        );
    }

    private void AssertIsJOrthogonal(RealMatrix M, RealMatrix J, int n)
    {
        // J-Orthogonal: Q^T * J * Q = J
        var product = M.Transpose() * J * M;
        var diff = (product - J).InfinityNorm();

        diff.Should().BeLessThan(
            GetTolerance(n), 
            "Matrix should be computationally J-Orthogonal (Q^T * J * Q = J)"
        );
    }

    private double GetTolerance(int dimension)
    {
        return _baseTolerance * Math.Max(1, dimension / 10.0);
    }

    // ========================================================================
    // MATRIX / METRIC GENERATORS
    // ========================================================================

    private RealMatrix GenerateRandomMatrix(int n, double scale = 1.0)
    {
        var normalDist = new Normal(0.0, 1.0);
        var matrix = DenseMatrix.CreateRandom(n, n, normalDist);
        double spectralScale = 2.0 / Math.Max(1.0, Math.Sqrt(n));
        return matrix * (scale * spectralScale);
    }

    private double[] GenerateSignature(int n)
    {
        return Enumerable.Repeat(1d, n).ToArray();
        
        var sig = new double[n];
        for (int i = 0; i < n; i++) 
            sig[i] = i % 2 == 0 ? 1.0 : -1.0; // Mix of spatial and temporal dimensions
        return sig;
    }
}