using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Bivectors3D;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundPointPairFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => ImaginaryRoundPointPairFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundPointPairFromPoints(Float64ScalarRange parameterRange, Float64Path3D point1Curve, Float64Path3D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundPointPairFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundPointPair(double squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundPointPair(Float64ScalarRange parameterRange, double squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundPointPair(
                squaredRadius,
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundPointPair(Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundPointPair(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundPointPair(Float64ScalarRange parameterRange, Float64ScalarSignal squaredRadius, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundPointPair(
                squaredRadius.GetValue(t),
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(double radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundCircle(
                radius,
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarRange parameterRange, double radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundCircle(
                radius,
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarSignal radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarRange parameterRange, Float64ScalarSignal radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                centerCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(double radius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundCircle(
                radius,
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarRange parameterRange, double radius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundCircle(
                radius,
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarSignal radius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarRange parameterRange, Float64ScalarSignal radius, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(double radius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundCircle(
                radius,
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarRange parameterRange, double radius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundCircle(
                radius,
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarSignal radius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundCircle(Float64ScalarRange parameterRange, Float64ScalarSignal radius, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundCircle(
                radius.GetValue(t),
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundSphereFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve, Float64Path3D point4Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => ImaginaryRoundSphereFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t),
                point4Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundSphereFromPoints(Float64ScalarRange parameterRange, Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve, Float64Path3D point4Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundSphereFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t),
                point4Curve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundSphere(double radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundSphere(
                radius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundSphere(Float64ScalarRange parameterRange, double radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundSphere(
                radius,
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundSphere(Float64ScalarSignal radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => ImaginaryRoundSphere(
                radius.GetValue(t),
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ImaginaryRoundSphere(Float64ScalarRange parameterRange, Float64ScalarSignal radius, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => ImaginaryRoundSphere(
                radius.GetValue(t),
                centerCurve.GetValue(t)
            )
        );
    }


}