using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

/// <summary>
/// Comprehensive examples demonstrating the use of Schur decomposition on skew-symmetric matrices
/// using the new sparse API.
/// </summary>
public class SparseSkewSymmetricMatrixSchurReductionExamples
{
    public static XGaFloat64Processor Processor 
        => XGaFloat64Processor.Euclidean;

    public void RunAllExamples()
    {
        Console.WriteLine("=== BIVECTOR SCHUR DECOMPOSITION EXAMPLES (New API) ===");
        Console.WriteLine("Implementing Real Schur Decomposition using SparseSkewSymmetricMatrix\n");

        Example1_SimpleRotation();
        Example2_MultipleRotationPlanes();
        Example3_PhysicalInterpretation();
        Example4_MatrixVsBivectorComparison();
        Example5_GeometricEvolution();

        Console.WriteLine("=== ALL EXAMPLES COMPLETED ===");
    }

    private void Example1_SimpleRotation()
    {
        Console.WriteLine("--- EXAMPLE 1: Simple 2D Rotation ---");
        var framework = new SparseSkewSymmetricMatrixSchurReduction(2);
        var rotationStrength = Math.PI / 4;
        var bivector = Processor.VectorTerm(0).Op(Processor.VectorTerm(1)).Times(rotationStrength);

        Console.WriteLine($"Original bivector: {rotationStrength/Math.PI:F3}π * e₀∧e₁");
        Console.WriteLine("Matrix representation:");
        Console.WriteLine(bivector.ToSkewSymmetricMatrix());

        var result = framework.Decompose(bivector);
        Console.WriteLine($"\nSuccess: {result.Success}");
        Console.WriteLine($"Canonical form: {result.Canonical.ToDenseMatrix()}");
        Console.WriteLine($"Off-block error: {result.OffBlockError:E}");
        Console.WriteLine("✓ Example 1 completed\n");
    }

    private void Example2_MultipleRotationPlanes()
    {
        Console.WriteLine("--- EXAMPLE 2: Multiple Orthogonal Rotation Planes in 4D ---");
        var framework = new SparseSkewSymmetricMatrixSchurReduction(4);
        var composer = Processor.CreateBivectorComposer();
        composer.SetBivectorTerm(0, 1, 2.0);
        composer.SetBivectorTerm(2, 3, 1.0);
        var bivector = composer.GetBivector();

        Console.WriteLine("Original bivector: 2.0*e₀∧e₁ + 1.0*e₂∧e₃");
        Console.WriteLine("Matrix:\n" + bivector.ToSkewSymmetricMatrix());

        var result = framework.Decompose(bivector);
        Console.WriteLine($"\nSuccess: {result.Success}");
        Console.WriteLine($"Canonical planes: {result.Planes.Count}");
        foreach (var p in result.Planes)
            Console.WriteLine($"  Plane ({p.RowIndex},{p.ColIndex}) with ω = {p.Omega:F3}");

        var rec = result.ReconstructOriginal(result.Canonical);
        var err = rec.DifferenceNormSquared(result.Original);
        Console.WriteLine($"Reconstruction error (norm²): {err:E}");
        Console.WriteLine("✓ Example 2 completed\n");
    }

    private void Example3_PhysicalInterpretation()
    {
        Console.WriteLine("--- EXAMPLE 3: Physical Interpretation - Angular Velocity Tensor ---");
        var framework = new SparseSkewSymmetricMatrixSchurReduction(3);
        var composer = Processor.CreateBivectorComposer();
        composer.SetBivectorTerm(0, 1, 3.0);   // ωz
        composer.SetBivectorTerm(1, 2, 2.0);   // ωx
        composer.SetBivectorTerm(0, 2, -1.0);  // ωy
        var bivector = composer.GetBivector();

        Console.WriteLine("Original bivector: 3.0*e₀∧e₁ + 2.0*e₁∧e₂ - 1.0*e₀∧e₂");
        Console.WriteLine("Matrix:\n" + bivector.ToSkewSymmetricMatrix());

        var result = framework.Decompose(bivector);
        Console.WriteLine($"\nSuccess: {result.Success}");
        Console.WriteLine($"Canonical planes:");
        foreach (var p in result.Planes)
            Console.WriteLine($"  Plane ({p.RowIndex},{p.ColIndex}) with ω = {p.Omega:F3}");

        // Show that the canonical form is block-diagonal
        Console.WriteLine("\nCanonical matrix:");
        Console.WriteLine(result.Canonical.ToDenseMatrix());

        Console.WriteLine($"Norm preservation error: {result.NormPreservationError:E}");
        Console.WriteLine("✓ Example 3 completed\n");
    }

    private void Example4_MatrixVsBivectorComparison()
    {
        Console.WriteLine("--- EXAMPLE 4: Matrix vs Bivector Approach Comparison ---");
        var framework = new SparseSkewSymmetricMatrixSchurReduction(3);
        var matrix = (new double[,]
        {
            {  0,  4, -2 },
            { -4,  0,  3 },
            {  2, -3,  0 }
        }).ToMathNetDenseMatrix();

        Console.WriteLine("Input skew-symmetric matrix:\n" + matrix);

        // Matrix-based
        Console.WriteLine("\n=== MATRIX-BASED ===");
        var matrixResult = framework.Decompose(matrix);
        Console.WriteLine($"Success: {matrixResult.Success}");
        Console.WriteLine($"Off-block error: {matrixResult.OffBlockError:E}");

        // Bivector-based
        Console.WriteLine("\n=== BIVECTOR-BASED ===");
        var bivector = Processor.MatrixToBivector(matrix, framework.Options.Tolerance);
        var bivResult = framework.Decompose(bivector);
        Console.WriteLine($"Success: {bivResult.Success}");
        Console.WriteLine($"Off-block error: {bivResult.OffBlockError:E}");

        // Compare canonical forms
        var matCanonical = matrixResult.Canonical.ToDenseMatrix();
        var bivCanonical = bivResult.Canonical.ToDenseMatrix();
        var diff = (matCanonical - bivCanonical).L2Norm();
        Console.WriteLine($"\nDifference between canonical forms: {diff:E}");

        Console.WriteLine("✓ Example 4 completed\n");
    }

    private void Example5_GeometricEvolution()
    {
        Console.WriteLine("--- EXAMPLE 5: Geometric Evolution of Rotational Systems ---");
        var framework = new SparseSkewSymmetricMatrixSchurReduction(4);
        var composer = Processor.CreateBivectorComposer();
        composer.SetBivectorTerm(0, 1, 1.0);
        composer.SetBivectorTerm(2, 3, 5.0);
        composer.SetBivectorTerm(0, 2, 0.5);
        composer.SetBivectorTerm(1, 3, 0.3);
        var bivector = composer.GetBivector();

        Console.WriteLine("Dynamical system bivector:\n" + bivector);

        var result = framework.Decompose(bivector);
        Console.WriteLine($"\nSuccess: {result.Success}");
        Console.WriteLine($"Canonical planes:");
        foreach (var p in result.Planes)
        {
            var freq = Math.Abs(p.Omega);
            var period = 2 * Math.PI / freq;
            Console.WriteLine($"  Plane ({p.RowIndex},{p.ColIndex}): ω = {freq:F3}, T = {period:F3}");
        }

        // Demonstrate matrix exponential
        var expMatrix = result.GetExp();
        Console.WriteLine("\nMatrix exponential exp(B) (first 4x4):");
        Console.WriteLine(expMatrix);

        Console.WriteLine($"Reconstruction error: {result.RecoveryError:E}");
        Console.WriteLine("✓ Example 5 completed\n");
    }
}