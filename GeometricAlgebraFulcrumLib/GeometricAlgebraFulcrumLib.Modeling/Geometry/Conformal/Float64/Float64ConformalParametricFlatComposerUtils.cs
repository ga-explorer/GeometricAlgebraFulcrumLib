using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Bivectors3D;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPoint(Float64Path3D positionCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            positionCurve.TimeRange,
            t => FlatPoint(
                positionCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPoint(Float64ScalarRange timeRange, Float64Path3D positionCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => FlatPoint(
                positionCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatLineFromPoints(Float64Path2D point1Curve, Float64Path2D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => FlatLineFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatLineFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => FlatLineFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatLineFromPoints(Float64ScalarRange timeRange, Float64Path3D point1Curve, Float64Path3D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => FlatLineFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatLine(Float64Path2D positionCurve, Float64Path2D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            positionCurve.TimeRange,
            t => FlatLine(
                positionCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatLine(Float64Path3D positionCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            positionCurve.TimeRange,
            t => FlatLine(
                positionCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatLine(Float64ScalarRange timeRange, Float64Path3D positionCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => FlatLine(
                positionCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPlaneFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => FlatPlaneFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPlaneFromPoints(Float64ScalarRange timeRange, Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => FlatPlaneFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPlane(Float64Path3D positionCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            positionCurve.TimeRange,
            t => FlatPlane(
                positionCurve.GetValue(t),
                positionCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPlane(Float64ScalarRange timeRange, Float64Path3D positionCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => FlatPlane(
                positionCurve.GetValue(t),
                positionCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPlane(Float64Path3D positionCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            positionCurve.TimeRange,
            t => FlatPlane(
                positionCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPlane(Float64ScalarRange timeRange, Float64Path3D positionCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => FlatPlane(
                positionCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPlane(Float64Path3D positionCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            positionCurve.TimeRange,
            t => FlatPlane(
                positionCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement FlatPlane(Float64ScalarRange timeRange, Float64Path3D positionCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            timeRange,
            t => FlatPlane(
                positionCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

}