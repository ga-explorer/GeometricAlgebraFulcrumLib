using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Processors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Orthogonal;

/// <summary>
/// The results of factorizing a square matrix Q with k Householder reflections:
/// Q = H₀·H₁⋯H_{k−1}·R, where each reflection is Hᵢ = I − 2·vᵢ·vᵢᵀ with a unit Householder
/// vector vᵢ (‖vᵢ‖ = 1) and R is the final (upper-triangular) matrix left after the sweep.
/// <para>When Q is orthogonal, R reduces to a diagonal signature matrix S = diag(±1), and the
/// k reflections together with the basis reflections for the −1 diagonal entries give the
/// complete orthogonal factorization Q = H₀⋯H_{k−1}·S.</para>
/// </summary>
public sealed class HouseholderFactorizationResults
{
    /// <summary>The k unit Householder vectors v₀, …, v_{k−1} defining the reflections, in application order.</summary>
    private readonly IReadOnlyList<Vector<double>> _mainHouseholderVectors;

    /// <summary>The original matrix Q that was factorized.</summary>
    public Matrix<double> OriginalMatrix { get; }

    /// <summary>The final matrix R of the factorization Q = H₀·H₁⋯H_{k−1}·R.</summary>
    public Matrix<double> FinalMatrix { get; }

    /// <summary>The common dimension n of the square matrices.</summary>
    public int Size { get; }

    /// <summary>The zero tolerance used to clean small scalars during the factorization.</summary>
    public double Tolerance { get; }

    /// <summary>
    /// Constructs the factorization results.
    /// </summary>
    /// <param name="originalMatrix">The factorized matrix Q.</param>
    /// <param name="finalMatrix">The final matrix R after applying all reflections.</param>
    /// <param name="householderVectors">The unit Householder vectors v₀, …, v_{k−1}.</param>
    /// <param name="tolerance">The zero tolerance used for cleaning small scalars.</param>
    internal HouseholderFactorizationResults(Matrix<double> originalMatrix, Matrix<double> finalMatrix, IReadOnlyList<Vector<double>> householderVectors, double tolerance = Float64Utils.DefaultTolerance)
    {
        OriginalMatrix = originalMatrix;
        FinalMatrix = finalMatrix;
        _mainHouseholderVectors = householderVectors;
        Tolerance = tolerance;
        Size = originalMatrix.Size();
    }

    /// <summary>
    /// Returns true when the factorized matrix is orthogonal: the final matrix R is then a
    /// diagonal signature matrix with entries ±1 (checked as near-unit diagonal).
    /// </summary>
    /// <returns>True when Q is orthogonal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsOrthogonal()
    {
        return FinalMatrix.IsNearUnitDiagonal(Tolerance);
    }

    /// <summary>
    /// Reconstructs the original matrix from the factorization data:
    /// Q = H₀·H₁⋯H_{k−1}·R, evaluated right-to-left from R by pre-multiplying the reflected
    /// Householder matrices in reverse application order. Scalars with magnitude below the
    /// tolerance are cleared from the result.
    /// </summary>
    /// <returns>The reconstructed matrix Q.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Matrix<double> ReconstructMatrix()
    {
        // Fold the reflections in reverse order over R:
        // acc ← H_{k−1}·R, then H_{k−2}·H_{k−1}·R, …, ending at H₀·H₁⋯H_{k−1}·R
        var matrixR = _mainHouseholderVectors
            .AsEnumerable()
            .Reverse()
            .Select(v => v.ToDenseHouseholderMatrix(true))
            .Aggregate(
                FinalMatrix,
                (matrixR, householderMatrix) => householderMatrix * matrixR
            );

        matrixR.RemoveSmallScalars(Tolerance);

        return matrixR;
    }

    /// <summary>
    /// Returns the total number of Householder reflections of the factorization: the k main
    /// reflections plus, when Q is orthogonal and basis reflections are requested, one
    /// reflection per negative diagonal entry of R (each entry Rᵢᵢ = −1 contributes the
    /// basis reflection eᵢ·eᵢᵀ-flip, so Q = H₀⋯H_{k−1}·∏ᵢ (I − 2·eᵢeᵢᵀ)).
    /// </summary>
    /// <param name="includeBasisReflections">When true (default) and Q is orthogonal, the
    /// basis reflections of the negative diagonal items are counted too.</param>
    /// <returns>The number of Householder reflections.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHouseholderVectorsCount(bool includeBasisReflections = true)
    {
        var c = _mainHouseholderVectors.Count;

        // An orthogonal Q leaves R = diag(±1); every −1 entry is one extra basis reflection
        if (includeBasisReflections && IsOrthogonal())
            c += FinalMatrix.GetNegativeDiagonalItemsCount();

        return c;
    }

    /// <summary>
    /// Enumerates the Householder reflection vectors of the factorization in application
    /// order: first the k unit vectors v₀, …, v_{k−1}, then — when requested and Q is
    /// orthogonal — the basis vectors eᵢ for every negative diagonal entry Rᵢᵢ = −1 of the
    /// final matrix (reflection in the hyperplane orthogonal to eᵢ).
    /// </summary>
    /// <param name="includeBasisReflections">When true (default) and Q is orthogonal, the
    /// basis reflections of the negative diagonal items are included.</param>
    /// <returns>The Householder vectors, each defining a reflection H = I − 2·v·vᵀ.</returns>
    public IEnumerable<Vector<double>> GetHouseholderVectors(bool includeBasisReflections = true)
    {
        foreach (var v in _mainHouseholderVectors)
            yield return v;

        // Basis reflections only exist for an orthogonal Q (R is a ±1 signature diagonal)
        if (!includeBasisReflections || !IsOrthogonal())
            yield break;

        foreach (var i in FinalMatrix.GetNegativeDiagonalItemIndices())
        {
            var v = SparseVector.Create(Size, 0);
            v.At(i, 1);

            yield return v;
        }
    }

    /// <summary>
    /// Enumerates the Householder reflection vectors as sparse geometric-algebra vectors of
    /// the given processor: the k main vectors v₀, …, v_{k−1} followed, when requested and Q is
    /// orthogonal, by the basis vectors eᵢ of the negative diagonal entries of R.
    /// </summary>
    /// <param name="processor">The Euclidean geometric algebra processor hosting the vectors.</param>
    /// <param name="includeBasisReflections">When true (default) and Q is orthogonal, the
    /// basis reflections of the negative diagonal items are included.</param>
    /// <returns>The Householder vectors as geometric-algebra vectors.</returns>
    public IEnumerable<XGaFloat64Vector> GetHouseholderXGaVectors(XGaFloat64Processor processor, bool includeBasisReflections = true)
    {
        foreach (var v in _mainHouseholderVectors)
            yield return processor.Vector(v);

        // Basis reflections only exist for an orthogonal Q (R is a ±1 signature diagonal)
        if (!includeBasisReflections || !IsOrthogonal())
            yield break;

        foreach (var i in FinalMatrix.GetNegativeDiagonalItemIndices())
            yield return processor.VectorTerm(i);
    }

    /// <summary>
    /// Returns the Householder versor: the geometric product of all Householder reflection
    /// vectors in reverse application order, V = v_{k−1}⋯v₁·v₀ (extended by the basis vectors
    /// of the negative diagonal entries when requested and Q is orthogonal). The versor
    /// sandwich V·x·V⁻¹ reproduces the action of the composed reflections on any vector x.
    /// </summary>
    /// <param name="processor">The Euclidean geometric algebra processor hosting the vectors.</param>
    /// <param name="includeBasisReflections">When true (default) and Q is orthogonal, the
    /// basis reflections of the negative diagonal items are included in the product.</param>
    /// <returns>The Householder versor as a multivector.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Multivector GetHouseholderVersor(XGaFloat64Processor processor, bool includeBasisReflections = true)
    {
        // Left-fold the Euclidean geometric product over the vectors in enumeration order,
        // building V = v_{k−1}⋯v₁·v₀ starting from the scalar unit
        return GetHouseholderXGaVectors(processor, includeBasisReflections)
            .AsEnumerable()
            .Aggregate(
                (XGaFloat64Multivector)processor.ScalarOne,
                (versor, householderVector) => householderVector.EGp(versor)
            );
    }
}
