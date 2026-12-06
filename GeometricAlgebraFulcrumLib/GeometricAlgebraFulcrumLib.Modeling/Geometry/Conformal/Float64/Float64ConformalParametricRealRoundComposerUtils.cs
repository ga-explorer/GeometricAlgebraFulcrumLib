using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Bivectors3D;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPairFromPoints(Float64Path2D point1Curve, Float64Path2D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => RealRoundPointPairFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPairFromPoints(Float64ScalarRange timeRange, Float64Path2D point1Curve, Float64Path2D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundPointPairFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPairFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => RealRoundPointPairFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPairFromPoints(Float64ScalarRange timeRange, Float64Path3D point1Curve, Float64Path3D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundPointPairFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPair(double squaredRadius, Float64Path2D centerCurve, Float64Path2D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPair(double squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPair(Float64ScalarRange timeRange, double squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPair(Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundPointPair(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundPointPair(Float64ScalarRange timeRange, Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundPointPair(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(double radius, Float64Path2D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundCircle(
                radius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarRange timeRange, double radius, Float64Path2D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircle(
                radius,
                centerCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(double radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundCircle(
                radius,
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarRange timeRange, double radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircle(
                radius,
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarSignal radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarRange timeRange, Float64ScalarSignal radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(double radius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundCircle(
                radius,
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarRange timeRange, double radius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircle(
                radius,
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarSignal radius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarRange timeRange, Float64ScalarSignal radius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(double radius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundCircle(
                radius,
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarRange timeRange, double radius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircle(
                radius,
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarSignal radius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundCircle(Float64ScalarRange timeRange, Float64ScalarSignal radius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundSphereFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve, Float64Path3D point4Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => RealRoundSphereFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t),
                point4Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundSphereFromPoints(Float64ScalarRange timeRange, Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve, Float64Path3D point4Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundSphereFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t),
                point4Curve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundSphere(double radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundSphere(
                radius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundSphere(Float64ScalarRange timeRange, double radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundSphere(
                radius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundSphere(Float64ScalarSignal radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RealRoundSphere(
                radius.GetValue(t),
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RealRoundSphere(Float64ScalarRange timeRange, Float64ScalarSignal radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundSphere(
                radius.GetValue(t),
                centerCurve.GetValue(t)
            )
        );
    }


}