namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;

/// <summary>
/// Classifies the structure of a quadratic space's metric matrix M, so that callers can pick specialised code
/// paths without inspecting the matrix entries.
/// </summary>
public enum QuadraticSpaceMetricMatrixKind
{
    /// <summary>M is the identity matrix (positive-definite Euclidean metric).</summary>
    Euclidean = 0,

    /// <summary>M is diagonal, with entries in {−1, 0, +1} in canonical form or other diagonal values.</summary>
    Diagonal = 1,

    /// <summary>M is a general symmetric matrix that is not necessarily diagonal.</summary>
    Symmetric = 2,

    /// <summary>M has the Witt form: null pairs [[0, 1], [1, 0]] together with a diagonal tail of ±1 entries.</summary>
    Witt = 3
}
