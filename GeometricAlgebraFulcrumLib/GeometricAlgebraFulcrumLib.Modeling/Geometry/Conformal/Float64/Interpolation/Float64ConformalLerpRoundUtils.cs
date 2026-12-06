using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpRoundUtils
{
    public static Float64ConformalRound LerpPoint2D(this double t, Float64ConformalRound point1, Float64ConformalRound point2)
    {
        Debug.Assert(
            point1.IsPoint &&
            point2.IsPoint
        );

        var s = 1d - t;

        var weight =
            s * point1.Weight + t * point2.Weight;

        var center =
            s * point1.CenterToVector2D() + t * point2.CenterToVector2D();

        return Float64ConformalSpace4D.Instance.RoundPoint(
            weight,
            center
        );
    }

    public static Float64ConformalRound LerpPoint3D(this double t, Float64ConformalRound point1, Float64ConformalRound point2)
    {
        Debug.Assert(
            point1.IsPoint &&
            point2.IsPoint
        );

        var s = 1d - t;

        var weight =
            s * point1.Weight + t * point2.Weight;

        var center =
            s * point1.CenterToVector3D() + t * point2.CenterToVector3D();

        return Float64ConformalSpace5D.Instance.RoundPoint(
            weight,
            center
        );
    }

    public static Float64ConformalRound LerpPointPair2D(this double t, Float64ConformalRound pointPair1, Float64ConformalRound pointPair2)
    {
        Debug.Assert(
            pointPair1.IsRoundPointPair &&
            pointPair2.IsRoundPointPair
        );

        var s = 1d - t;

        var weight =
            s * pointPair1.Weight + t * pointPair2.Weight;

        var radiusSquared =
            s * pointPair1.RadiusSquared + t * pointPair2.RadiusSquared;

        var center =
            s * pointPair1.CenterToVector2D() + t * pointPair2.CenterToVector2D();

        var directionVector1 = pointPair1.AttitudeToVector2D();
        var directionVector2 = pointPair2.AttitudeToVector2D();

        if (directionVector1.IsNearOppositeToUnit(directionVector2))
        {
            radiusSquared = 0;
        }

        var angle = directionVector1.GetAngleWithUnit(directionVector2).RadiansTimes(t);

        var directionVector =
            directionVector1.RotateToUnitVector(directionVector2, angle);

        return Float64ConformalSpace4D.Instance.RoundPointPair(
            weight,
            radiusSquared,
            center,
            directionVector
        );
    }

    public static Float64ConformalRound LerpPointPair3D(this double t, Float64ConformalRound pointPair1, Float64ConformalRound pointPair2)
    {
        Debug.Assert(
            pointPair1.IsRoundPointPair &&
            pointPair2.IsRoundPointPair
        );

        var s = 1d - t;

        var weight =
            s * pointPair1.Weight + t * pointPair2.Weight;

        var radiusSquared =
            s * pointPair1.RadiusSquared + t * pointPair2.RadiusSquared;

        var center =
            s * pointPair1.CenterToVector3D() + t * pointPair2.CenterToVector3D();

        var directionVector1 = pointPair1.AttitudeToVector3D();
        var directionVector2 = pointPair2.AttitudeToVector3D();

        if (directionVector1.IsNearOppositeToUnit(directionVector2))
        {
            radiusSquared = 0;
        }

        var angle = directionVector1.GetAngleWithUnit(directionVector2).RadiansTimes(t);

        var directionVector =
            directionVector1.RotateToUnitVector(directionVector2, angle);

        return Float64ConformalSpace5D.Instance.RoundPointPair(
            weight,
            radiusSquared,
            center,
            directionVector
        );
    }

    public static Float64ConformalRound LerpCircle2D(this double t, Float64ConformalRound circle1, Float64ConformalRound circle2)
    {
        Debug.Assert(
            circle1.IsRoundCircle &&
            circle2.IsRoundCircle
        );

        var s = 1d - t;

        var weight =
            s * circle1.Weight + t * circle2.Weight;

        var radiusSquared =
            s * circle1.RadiusSquared + t * circle2.RadiusSquared;

        var center =
            s * circle1.CenterToVector2D() + t * circle2.CenterToVector2D();

        return Float64ConformalSpace4D.Instance.RoundCircle(
            weight,
            radiusSquared,
            center,
            LinFloat64Bivector2D.E12
        );
    }

    public static Float64ConformalRound LerpCircle3D(this double t, Float64ConformalRound circle1, Float64ConformalRound circle2)
    {
        Debug.Assert(
            circle1.IsRoundCircle &&
            circle2.IsRoundCircle
        );

        var s = 1d - t;

        var weight =
            s * circle1.Weight + t * circle2.Weight;

        var radiusSquared =
            s * circle1.RadiusSquared + t * circle2.RadiusSquared;

        var center =
            s * circle1.CenterToVector3D() + t * circle2.CenterToVector3D();

        var normal1 = circle1.AttitudeNormalToVector3D();
        var normal2 = circle2.AttitudeNormalToVector3D();

        if (normal1.IsNearOppositeToUnit(normal2))
        {
            radiusSquared = 0;
        }

        var angle = normal1.GetAngleWithUnit(normal2).RadiansTimes(t);

        var directionBivector =
            normal1.RotateToUnitVector(normal2, angle).NormalToUnitDirection3D();

        return Float64ConformalSpace5D.Instance.RoundCircle(
            weight,
            radiusSquared,
            center,
            directionBivector
        );
    }

    public static Float64ConformalRound LerpSphere3D(this double t, Float64ConformalRound sphere1, Float64ConformalRound sphere2)
    {
        Debug.Assert(
            sphere1.IsRoundSphere &&
            sphere2.IsRoundSphere
        );

        var s = 1d - t;

        var weight =
            s * sphere1.Weight + t * sphere2.Weight;

        var radiusSquared =
            s * sphere1.RadiusSquared + t * sphere2.RadiusSquared;

        var center =
            s * sphere1.CenterToVector3D() + t * sphere2.CenterToVector3D();

        return Float64ConformalSpace5D.Instance.RoundSphere(
            weight,
            radiusSquared,
            center
        );
    }
}
