using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpDirectionUtils
{
    public static Float64ConformalDirection LerpLine2D(this double t, Float64ConformalDirection line1, Float64ConformalDirection line2)
    {
        Debug.Assert(
            line1.IsLine &&
            line2.IsLine
        );

        var s = 1d - t;

        var weight =
            s * line1.Weight + t * line2.Weight;

        var directionVector1 = line1.AttitudeToVector2D();
        var directionVector2 = line2.AttitudeToVector2D();

        var angle = directionVector1.GetAngleWithUnit(directionVector2).RadiansTimes(t);

        var directionVector =
            directionVector1.RotateToUnitVector(directionVector2, angle);

        return Float64ConformalSpace5D.Instance.DirectionLine(
            weight,
            directionVector
        );
    }

    public static Float64ConformalDirection LerpLine3D(this double t, Float64ConformalDirection line1, Float64ConformalDirection line2)
    {
        Debug.Assert(
            line1.IsLine &&
            line2.IsLine
        );

        var s = 1d - t;

        var weight =
            s * line1.Weight + t * line2.Weight;

        var directionVector1 = line1.AttitudeToVector3D();
        var directionVector2 = line2.AttitudeToVector3D();

        var angle = directionVector1.GetAngleWithUnit(directionVector2).RadiansTimes(t);

        var directionVector =
            directionVector1.RotateToUnitVector(directionVector2, angle);

        return Float64ConformalSpace5D.Instance.DirectionLine(
            weight,
            directionVector
        );
    }

    public static Float64ConformalDirection LerpPlane3D(this double t, Float64ConformalDirection plane1, Float64ConformalDirection plane2)
    {
        Debug.Assert(
            plane1.IsPlane &&
            plane2.IsPlane
        );

        var s = 1d - t;

        var weight =
            s * plane1.Weight + t * plane2.Weight;

        var normal1 = plane1.AttitudeNormalToVector3D();
        var normal2 = plane2.AttitudeNormalToVector3D();

        var angle = normal1.GetAngleWithUnit(normal2).RadiansTimes(t);

        var directionBivector =
            normal1.RotateToUnitVector(normal2, angle).NormalToUnitDirection3D();

        return Float64ConformalSpace5D.Instance.DirectionPlane(
            weight,
            directionBivector
        );
    }

}