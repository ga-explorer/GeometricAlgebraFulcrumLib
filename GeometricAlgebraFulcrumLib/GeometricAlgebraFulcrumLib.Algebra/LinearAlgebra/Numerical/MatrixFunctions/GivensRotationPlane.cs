namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.MatrixFunctions;

/// <summary>
/// Identifies a canonical rotation plane of a matrix, spanned by the coordinate axes RowIndex = i
/// and ColIndex = j, together with a scalar coefficient Omega = ω associated with that plane.
/// </summary>
/// <param name="RowIndex">First index i of the rotation plane.</param>
/// <param name="ColIndex">Second index j of the rotation plane.</param>
/// <param name="Omega">Scalar coefficient ω attached to the plane.</param>
public readonly record struct GivensRotationPlane(int RowIndex, int ColIndex, double Omega);
