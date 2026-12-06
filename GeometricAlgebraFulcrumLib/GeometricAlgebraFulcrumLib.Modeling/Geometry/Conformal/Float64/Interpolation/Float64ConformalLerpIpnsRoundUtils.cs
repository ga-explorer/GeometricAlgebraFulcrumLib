using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpIpnsRoundUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsRoundPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint2D(
            blade1.DecodeIpnsRound.Round(),
            blade2.DecodeIpnsRound.Round()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsRoundPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint3D(
            blade1.DecodeIpnsRound.Round(),
            blade2.DecodeIpnsRound.Round()
        ).EncodeAsIpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsRoundPointPair2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPointPair2D(
            blade1.DecodeIpnsRound.Round(),
            blade2.DecodeIpnsRound.Round()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsRoundPointPair3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPointPair3D(
            blade1.DecodeIpnsRound.Round(),
            blade2.DecodeIpnsRound.Round()
        ).EncodeAsIpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsRoundCircle2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpCircle2D(
            blade1.DecodeIpnsRound.Round(),
            blade2.DecodeIpnsRound.Round()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsRoundCircle3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpCircle3D(
            blade1.DecodeIpnsRound.Round(),
            blade2.DecodeIpnsRound.Round()
        ).EncodeAsIpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsRoundSphere3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpSphere3D(
            blade1.DecodeIpnsRound.Round(),
            blade2.DecodeIpnsRound.Round()
        ).EncodeAsIpnsBlade();
    }

}