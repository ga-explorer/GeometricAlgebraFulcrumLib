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
    public Float64ConformalParametricElement DirectionLine(Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            vectorCurve.TimeRange,
            t => DirectionLine(
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement DirectionLine(Float64ScalarRange parameterRange, Float64Path3D vectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => DirectionLine(
                vectorCurve.GetValue(t).ToMathNetVector()
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement DirectionPlane(IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            bivectorCurve.TimeRange,
            t => DirectionPlane(
                bivectorCurve.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement DirectionPlane(Float64ScalarRange parameterRange, IParametricBivector3D bivectorCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => DirectionPlane(
                bivectorCurve.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement DirectionPlaneFromNormal(Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            normalCurve.TimeRange,
            t => DirectionPlane(
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement DirectionPlaneFromNormal(Float64ScalarRange parameterRange, Float64Path3D normalCurve)
    {
        return Float64ConformalParametricElement.Create(
            this,
            parameterRange,
            t => DirectionPlane(
                normalCurve.GetValue(t).NormalToUnitDirection3D()
            )
        );
    }


}