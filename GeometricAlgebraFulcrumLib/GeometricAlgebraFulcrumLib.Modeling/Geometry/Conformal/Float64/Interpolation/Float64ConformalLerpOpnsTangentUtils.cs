using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpOpnsTangentUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsTangentPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint2D(
            blade1.DecodeOpnsTangent.Tangent(),
            blade2.DecodeOpnsTangent.Tangent()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsTangentPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint3D(
            blade1.DecodeOpnsTangent.Tangent(),
            blade2.DecodeOpnsTangent.Tangent()
        ).EncodeAsOpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsTangentLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine2D(
            blade1.DecodeOpnsTangent.Tangent(),
            blade2.DecodeOpnsTangent.Tangent()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsTangentLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine3D(
            blade1.DecodeOpnsTangent.Tangent(),
            blade2.DecodeOpnsTangent.Tangent()
        ).EncodeAsOpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsTangentPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPlane3D(
            blade1.DecodeOpnsTangent.Tangent(),
            blade2.DecodeOpnsTangent.Tangent()
        ).EncodeAsOpnsBlade();
    }

}