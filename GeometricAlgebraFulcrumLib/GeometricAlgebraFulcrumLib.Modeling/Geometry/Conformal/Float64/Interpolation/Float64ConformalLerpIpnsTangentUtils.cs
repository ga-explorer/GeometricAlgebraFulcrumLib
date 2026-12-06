using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpIpnsTangentUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsTangentPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint2D(
            blade1.DecodeIpnsTangent.Tangent(),
            blade2.DecodeIpnsTangent.Tangent()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsTangentPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint3D(
            blade1.DecodeIpnsTangent.Tangent(),
            blade2.DecodeIpnsTangent.Tangent()
        ).EncodeAsIpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsTangentLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine2D(
            blade1.DecodeIpnsTangent.Tangent(),
            blade2.DecodeIpnsTangent.Tangent()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsTangentLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine3D(
            blade1.DecodeIpnsTangent.Tangent(),
            blade2.DecodeIpnsTangent.Tangent()
        ).EncodeAsIpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsTangentPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPlane3D(
            blade1.DecodeIpnsTangent.Tangent(),
            blade2.DecodeIpnsTangent.Tangent()
        ).EncodeAsIpnsBlade();
    }

}