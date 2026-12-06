using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;

public interface ILinFloat64Multivector3D :
    IFloat64LinearAlgebraElement,
    IReadOnlyList<Float64Scalar>
{
    double Scalar { get; }

    double Scalar1 { get; }

    double Scalar2 { get; }

    double Scalar3 { get; }

    double Scalar12 { get; }

    double Scalar13 { get; }

    double Scalar23 { get; }

    double Scalar123 { get; }

    bool IsZero();

    bool IsNearZero(double tolerance = 1e-12d);

    double L2Norm();

    double L2NormSquared();

    LinFloat64Multivector3D ToMultivector3D();
}