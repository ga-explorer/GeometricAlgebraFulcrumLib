using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;

public static class Float64ConformalLerpOpnsFlatUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint2D(
            blade1.DecodeOpnsFlat.Flat(),
            blade2.DecodeOpnsFlat.Flat()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector2D vgaProbePoint)
    {
        return t.LerpPoint2D(
            blade1.DecodeOpnsFlat.Flat(vgaProbePoint.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeOpnsFlat.Flat(vgaProbePoint.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade vgaProbePoint)
    {
        return t.LerpPoint2D(
            blade1.DecodeOpnsFlat.Flat(vgaProbePoint),
            blade2.DecodeOpnsFlat.Flat(vgaProbePoint)
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint3D(
            blade1.DecodeOpnsFlat.Flat(),
            blade2.DecodeOpnsFlat.Flat()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector3D vgaProbePoint)
    {
        return t.LerpPoint3D(
            blade1.DecodeOpnsFlat.Flat(vgaProbePoint.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeOpnsFlat.Flat(vgaProbePoint.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade vgaProbePoint)
    {
        return t.LerpPoint3D(
            blade1.DecodeOpnsFlat.Flat(vgaProbePoint),
            blade2.DecodeOpnsFlat.Flat(vgaProbePoint)
        ).EncodeAsOpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine2D(
            blade1.DecodeOpnsFlat.Flat(),
            blade2.DecodeOpnsFlat.Flat()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector2D egaProbeLine)
    {
        return t.LerpLine2D(
            blade1.DecodeOpnsFlat.Flat(egaProbeLine.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeOpnsFlat.Flat(egaProbeLine.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade egaProbeLine)
    {
        return t.LerpLine2D(
            blade1.DecodeOpnsFlat.Flat(egaProbeLine),
            blade2.DecodeOpnsFlat.Flat(egaProbeLine)
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine3D(
            blade1.DecodeOpnsFlat.Flat(),
            blade2.DecodeOpnsFlat.Flat()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector3D egaProbeLine)
    {
        return t.LerpLine3D(
            blade1.DecodeOpnsFlat.Flat(egaProbeLine.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeOpnsFlat.Flat(egaProbeLine.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade egaProbeLine)
    {
        return t.LerpLine3D(
            blade1.DecodeOpnsFlat.Flat(egaProbeLine),
            blade2.DecodeOpnsFlat.Flat(egaProbeLine)
        ).EncodeAsOpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPlane3D(
            blade1.DecodeOpnsFlat.Flat(),
            blade2.DecodeOpnsFlat.Flat()
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector3D egaProbePlane)
    {
        return t.LerpPlane3D(
            blade1.DecodeOpnsFlat.Flat(egaProbePlane.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeOpnsFlat.Flat(egaProbePlane.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsOpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpOpnsFlatPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade egaProbePlane)
    {
        return t.LerpPlane3D(
            blade1.DecodeOpnsFlat.Flat(egaProbePlane),
            blade2.DecodeOpnsFlat.Flat(egaProbePlane)
        ).EncodeAsOpnsBlade();
    }
}