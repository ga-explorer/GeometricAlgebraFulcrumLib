using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpTangentUtils
{
    public static Float64ConformalTangent LerpPoint2D(this double t, Float64ConformalTangent point1, Float64ConformalTangent point2)
    {
        Debug.Assert(
            point1.IsPoint &&
            point2.IsPoint
        );

        var s = 1d - t;

        var weight =
            s * point1.Weight + t * point2.Weight;

        var position =
            s * point1.PositionToVector2D() + t * point2.PositionToVector2D();

        return Float64ConformalSpace5D.Instance.TangentPoint(
            weight,
            position
        );
    }

    public static Float64ConformalTangent LerpPoint3D(this double t, Float64ConformalTangent point1, Float64ConformalTangent point2)
    {
        Debug.Assert(
            point1.IsPoint &&
            point2.IsPoint
        );

        var s = 1d - t;

        var weight =
            s * point1.Weight + t * point2.Weight;

        var position =
            s * point1.PositionToVector3D() + t * point2.PositionToVector3D();

        return Float64ConformalSpace5D.Instance.TangentPoint(
            weight,
            position
        );
    }

    public static Float64ConformalTangent LerpLine2D(this double t, Float64ConformalTangent line1, Float64ConformalTangent line2)
    {
        Debug.Assert(
            line1.IsLine &&
            line2.IsLine
        );

        var s = 1d - t;

        var weight =
            s * line1.Weight + t * line2.Weight;

        var position =
            s * line1.PositionToVector2D() + t * line2.PositionToVector2D();

        var directionVector1 = line1.AttitudeToVector2D();
        var directionVector2 = line2.AttitudeToVector2D();

        var angle = directionVector1.GetAngleWithUnit(directionVector2).RadiansTimes(t);

        var directionVector =
            directionVector1.RotateToUnitVector(directionVector2, angle);

        return Float64ConformalSpace5D.Instance.TangentLine(
            weight,
            position,
            directionVector
        );
    }

    public static Float64ConformalTangent LerpLine3D(this double t, Float64ConformalTangent line1, Float64ConformalTangent line2)
    {
        Debug.Assert(
            line1.IsLine &&
            line2.IsLine
        );

        var s = 1d - t;

        var weight =
            s * line1.Weight + t * line2.Weight;

        var position =
            s * line1.PositionToVector3D() + t * line2.PositionToVector3D();

        var directionVector1 = line1.AttitudeToVector3D();
        var directionVector2 = line2.AttitudeToVector3D();

        var angle = directionVector1.GetAngleWithUnit(directionVector2).RadiansTimes(t);

        var directionVector =
            directionVector1.RotateToUnitVector(directionVector2, angle);

        return Float64ConformalSpace5D.Instance.TangentLine(
            weight,
            position,
            directionVector
        );
    }

    public static Float64ConformalTangent LerpPlane3D(this double t, Float64ConformalTangent plane1, Float64ConformalTangent plane2)
    {
        Debug.Assert(
            plane1.IsPlane &&
            plane2.IsPlane
        );

        var s = 1d - t;

        var weight =
            s * plane1.Weight + t * plane2.Weight;

        var position =
            s * plane1.PositionToVector3D() + t * plane2.PositionToVector3D();

        var normal1 = plane1.AttitudeNormalToVector3D();
        var normal2 = plane2.AttitudeNormalToVector3D();

        var angle = normal1.GetAngleWithUnit(normal2).RadiansTimes(t);

        var directionBivector =
            normal1.RotateToUnitVector(normal2, angle).NormalToUnitDirection3D();

        return Float64ConformalSpace5D.Instance.TangentPlane(
            weight,
            position,
            directionBivector
        );
    }

}