using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Bivectors3D;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPoint(Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => TangentPoint(
                centerCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPoint(Float64ScalarRange parameterRange, Float64Path3D centerCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => TangentPoint(
                centerCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentLine(Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => TangentLine(
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentLine(Float64ScalarRange parameterRange, Float64Path3D centerCurve, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => TangentLine(
                centerCurve.GetValue(t).ToMathNetVector(),
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentLineFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => TangentLineFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentLineFromPoints(Float64ScalarRange parameterRange, Float64Path3D point1Curve, Float64Path3D point2Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => TangentLineFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPlane(Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => TangentPlane(
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPlane(Float64ScalarRange parameterRange, Float64Path3D centerCurve, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => TangentPlane(
                centerCurve.GetValue(t),
                bivectorCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPlaneFromNormal(Float64Path3D positionNormalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            positionNormalCurve.TimeRange,
            t => TangentPlane(
                positionNormalCurve.GetValue(t),
                positionNormalCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPlaneFromNormal(Float64ScalarRange parameterRange, Float64Path3D positionNormalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => TangentPlane(
                positionNormalCurve.GetValue(t),
                positionNormalCurve.GetDerivative1Value(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPlaneFromNormal(Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            centerCurve.TimeRange,
            t => TangentPlane(
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPlaneFromNormal(Float64ScalarRange parameterRange, Float64Path3D centerCurve, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => TangentPlane(
                centerCurve.GetValue(t),
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPlaneFromPoints(Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            point1Curve.TimeRange,
            t => TangentPlaneFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TangentPlaneFromPoints(Float64ScalarRange parameterRange, Float64Path3D point1Curve, Float64Path3D point2Curve, Float64Path3D point3Curve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => TangentPlaneFromPoints(
                point1Curve.GetValue(t),
                point2Curve.GetValue(t),
                point3Curve.GetValue(t)
            )
        );
    }

}