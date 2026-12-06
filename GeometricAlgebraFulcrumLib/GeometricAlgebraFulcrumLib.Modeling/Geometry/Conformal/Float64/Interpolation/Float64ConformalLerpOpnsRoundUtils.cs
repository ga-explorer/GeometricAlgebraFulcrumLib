using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpOpnsRoundUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsRoundPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint2D(
            blade1.DecodeOpnsRound.Round(),
            blade2.DecodeOpnsRound.Round()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsRoundPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint3D(
            blade1.DecodeOpnsRound.Round(),
            blade2.DecodeOpnsRound.Round()
        ).EncodeAsOpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsRoundPointPair2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPointPair2D(
            blade1.DecodeOpnsRound.Round(),
            blade2.DecodeOpnsRound.Round()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsRoundPointPair3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPointPair3D(
            blade1.DecodeOpnsRound.Round(),
            blade2.DecodeOpnsRound.Round()
        ).EncodeAsOpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsRoundCircle2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpCircle2D(
            blade1.DecodeOpnsRound.Round(),
            blade2.DecodeOpnsRound.Round()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsRoundCircle3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpCircle3D(
            blade1.DecodeOpnsRound.Round(),
            blade2.DecodeOpnsRound.Round()
        ).EncodeAsOpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsRoundSphere3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpSphere3D(
            blade1.DecodeOpnsRound.Round(),
            blade2.DecodeOpnsRound.Round()
        ).EncodeAsOpnsBlade();
    }

}