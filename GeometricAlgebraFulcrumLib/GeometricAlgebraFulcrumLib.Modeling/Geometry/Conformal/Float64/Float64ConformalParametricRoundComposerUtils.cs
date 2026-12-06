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
    public Float64ConformalParametricElement RoundPoint(Float64Path2D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundPoint(
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPoint(Float64ScalarRange timeRange, Float64Path2D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundPoint(
                centerCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPoint(Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundPoint(
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPoint(Float64ScalarRange timeRange, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundPoint(
                centerCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPointPair(double squaredRadius, Float64Path2D centerCurve, Float64Path2D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPointPair(Float64ScalarRange timeRange, double squaredRadius, Float64Path2D centerCurve, Float64Path2D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPointPair(Float64ScalarSignal squaredRadius, Float64Path2D centerCurve, Float64Path2D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundPointPair(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPointPair(Float64ScalarRange timeRange, Float64ScalarSignal squaredRadius, Float64Path2D centerCurve, Float64Path2D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundPointPair(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPointPair(double squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPointPair(Float64ScalarRange timeRange, double squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPointPair(Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundPointPair(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundPointPair(Float64ScalarRange timeRange, Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundPointPair(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(double squaredRadius, Float64Path2D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundCircle(
                squaredRadius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarRange timeRange, double squaredRadius, Float64Path2D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundCircle(
                squaredRadius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarSignal squaredRadius, Float64Path2D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundCircle(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarRange timeRange, Float64ScalarSignal squaredRadius, Float64Path2D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundCircle(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircleFromPoints(Float64Path2D point1Curve, Float64Path2D point2Curve, Float64Path2D point3Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => RealRoundCircleFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircleFromPoints(Float64ScalarRange timeRange, Float64Path2D point1Curve, Float64Path2D point2Curve, Float64Path2D point3Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircleFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircleFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => RealRoundCircleFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircleFromPoints(Float64ScalarRange timeRange, Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RealRoundCircleFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(double squaredRadius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundCircle(
                squaredRadius,
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarRange timeRange, double squaredRadius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundCircle(
                squaredRadius,
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarSignal squaredRadius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundCircle(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarRange timeRange, Float64ScalarSignal squaredRadius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundCircle(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(double squaredRadius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundCircle(
                squaredRadius,
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarRange timeRange, double squaredRadius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundCircle(
                squaredRadius,
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundCircle(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarRange timeRange, Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundCircle(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(double squaredRadius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundCircle(
                squaredRadius,
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarRange timeRange, double squaredRadius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundCircle(
                squaredRadius,
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundCircle(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundCircle(Float64ScalarRange timeRange, Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundCircle(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundSphere(double squaredRadius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundSphere(
                squaredRadius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundSphere(Float64ScalarRange timeRange, double squaredRadius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundSphere(
                squaredRadius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundSphere(Float64ScalarSignal squaredRadius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => RoundSphere(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RoundSphere(Float64ScalarRange timeRange, Float64ScalarSignal squaredRadius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => RoundSphere(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t)
            )
        );
    }

}