using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

//

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpIpnsDirectionUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsDirectionLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine2D(
            blade1.DecodeIpnsDirection.Direction(),
            blade2.DecodeIpnsDirection.Direction()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsDirectionLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine3D(
            blade1.DecodeIpnsDirection.Direction(),
            blade2.DecodeIpnsDirection.Direction()
        ).EncodeAsIpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsDirectionPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPlane3D(
            blade1.DecodeIpnsDirection.Direction(),
            blade2.DecodeIpnsDirection.Direction()
        ).EncodeAsIpnsBlade();
    }

}