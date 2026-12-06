using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;

/// <summary>
/// The results of reducing a square matrix Q with k Householder similarity transforms:
/// Q = H₀·H₁⋯H_{k−1}·R·H_{k−1}⋯H₁·H₀, where each reflection is Hᵢ = I − 2·vᵢ·vᵢᵀ with a unit
/// Householder vector vᵢ (‖vᵢ‖ = 1) and R is the reduced (tridiagonal / Hessenberg) matrix.
/// <para>When Q is orthogonal, R reduces to a diagonal signature matrix with entries ±1.</para>
/// </summary>
public sealed class HouseholderReductionResults
{
    /// <summary>The original matrix Q that was reduced.</summary>
    public Matrix<double> OriginalMatrix { get; }

    /// <summary>The reduced matrix R in the similarity form Q = H₀⋯H_{k−1}·R·H_{k−1}⋯H₀.</summary>
    public Matrix<double> ReducedMatrix { get; }

    /// <summary>The k unit Householder vectors v₀, …, v_{k−1} defining the transforms, in application order.</summary>
    public IReadOnlyList<Vector<double>> HouseholderVectors { get; }

    /// <summary>The common dimension n of the square matrices.</summary>
    public int Size { get; }

    /// <summary>The zero tolerance used to clean small scalars during the reduction.</summary>
    public double Tolerance { get; }

    /// <summary>
    /// Constructs the reduction results.
    /// </summary>
    /// <param name="originalMatrix">The reduced matrix Q.</param>
    /// <param name="finalMatrix">The reduced matrix R.</param>
    /// <param name="householderVectors">The unit Householder vectors v₀, …, v_{k−1}.</param>
    /// <param name="tolerance">The zero tolerance used for cleaning small scalars.</param>
    internal HouseholderReductionResults(Matrix<double> originalMatrix, Matrix<double> finalMatrix, IReadOnlyList<Vector<double>> householderVectors, double tolerance = Float64Utils.DefaultTolerance)
    {
        OriginalMatrix = originalMatrix;
        ReducedMatrix = finalMatrix;
        HouseholderVectors = householderVectors;
        Tolerance = tolerance;
        Size = originalMatrix.Size();
    }

    /// <summary>
    /// Returns true when the reduced matrix is orthogonal: R is then a diagonal signature
    /// matrix with entries ±1 (checked as near-unit diagonal).
    /// </summary>
    /// <returns>True when R is orthogonal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOrthogonal()
    {
        return ReducedMatrix.IsNearUnitDiagonal(Tolerance);
    }

    /// <summary>
    /// Reconstructs the original matrix from the reduction data:
    /// Q = H₀·H₁⋯H_{k−1}·R·H_{k−1}⋯H₁·H₀. The reflections are folded around R in reverse
    /// application order (R is first conjugated by H_{k−1}, then by H_{k−2}, and so on until
    /// H₀). Scalars with magnitude below the tolerance are cleared from the result.
    /// </summary>
    /// <returns>The reconstructed matrix Q.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Matrix<double> ReconstructMatrix()
    {
        // Fold the reflections around R in reverse order:
        // acc ← H_{k−1}·R·H_{k−1}, …, ending at H₀⋯H_{k−1}·R·H_{k−1}⋯H₀
        var matrixR = HouseholderVectors
            .AsEnumerable()
            .Reverse()
            .Select(v => v.ToDenseHouseholderMatrix(true))
            .Aggregate(
                ReducedMatrix,
                (matrixR, householderMatrix) => householderMatrix * matrixR * householderMatrix
            );

        matrixR.RemoveSmallScalars(Tolerance);

        return matrixR;
    }

    /// <summary>
    /// Returns the Householder vectors v₀, …, v_{k−1} as vectors of the given geometric
    /// algebra processor, in application order.
    /// </summary>
    /// <param name="processor">The Euclidean geometric algebra processor hosting the vectors.</param>
    /// <returns>The Householder vectors as geometric-algebra vectors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEnumerable<XGaFloat64Vector> GetHouseholderXGaVectors(XGaFloat64Processor processor)
    {
        return HouseholderVectors.Select(processor.Vector);
    }

    /// <summary>
    /// Returns the Householder versor: the geometric product of all Householder vectors in
    /// reverse application order, V = v_{k−1}⋯v₁·v₀. The versor sandwich V·x·V⁻¹ reproduces
    /// the action of the composed similarity transform on any vector x.
    /// </summary>
    /// <param name="processor">The Euclidean geometric algebra processor hosting the vectors.</param>
    /// <returns>The Householder versor as a multivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector GetHouseholderVersor(XGaFloat64Processor processor)
    {
        // Left-fold the Euclidean geometric product over the vectors in enumeration order,
        // building V = v_{k−1}⋯v₁·v₀ starting from the scalar unit
        return GetHouseholderXGaVectors(processor)
            .AsEnumerable()
            .Aggregate(
                (XGaFloat64Multivector)processor.ScalarOne,
                (versor, householderVector) => householderVector.EGp(versor)
            );
    }
}
