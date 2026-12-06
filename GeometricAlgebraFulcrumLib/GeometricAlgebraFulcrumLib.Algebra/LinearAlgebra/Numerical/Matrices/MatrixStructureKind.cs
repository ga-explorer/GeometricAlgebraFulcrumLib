namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;

/// <summary>
/// The supported algebraic structures for the generator matrix B of a
/// ground-truth exponential pair (B, A) with A = exp(B).
/// </summary>
public enum MatrixStructureKind
{
    /// <summary>B is diagonal.</summary>
    Diagonal,

    /// <summary>B is symmetric; A is symmetric positive definite.</summary>
    Symmetric,

    /// <summary>B is skew-symmetric; A is orthogonal.</summary>
    SkewSymmetric,

    /// <summary>B is a general dense matrix (includes complex-conjugate eigenvalue pairs).</summary>
    General,

    /// <summary>B is a general dense matrix with defective (Jordan) eigenvalues.</summary>
    GeneralDefective
}