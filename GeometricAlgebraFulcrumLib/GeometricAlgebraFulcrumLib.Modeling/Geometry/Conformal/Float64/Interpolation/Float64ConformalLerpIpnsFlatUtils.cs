using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Interpolation;


public static class Float64ConformalLerpIpnsFlatUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint2D(
            blade1.DecodeIpnsFlat.Flat(),
            blade2.DecodeIpnsFlat.Flat()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector2D vgaProbePoint)
    {
        return t.LerpPoint2D(
            blade1.DecodeIpnsFlat.Flat(vgaProbePoint.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeIpnsFlat.Flat(vgaProbePoint.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPoint2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade vgaProbePoint)
    {
        return t.LerpPoint2D(
            blade1.DecodeIpnsFlat.Flat(vgaProbePoint),
            blade2.DecodeIpnsFlat.Flat(vgaProbePoint)
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPoint3D(
            blade1.DecodeIpnsFlat.Flat(),
            blade2.DecodeIpnsFlat.Flat()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector3D vgaProbePoint)
    {
        return t.LerpPoint3D(
            blade1.DecodeIpnsFlat.Flat(vgaProbePoint.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeIpnsFlat.Flat(vgaProbePoint.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPoint3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade vgaProbePoint)
    {
        return t.LerpPoint3D(
            blade1.DecodeIpnsFlat.Flat(vgaProbePoint),
            blade2.DecodeIpnsFlat.Flat(vgaProbePoint)
        ).EncodeAsIpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine2D(
            blade1.DecodeIpnsFlat.Flat(),
            blade2.DecodeIpnsFlat.Flat()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector2D egaProbeLine)
    {
        return t.LerpLine2D(
            blade1.DecodeIpnsFlat.Flat(egaProbeLine.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeIpnsFlat.Flat(egaProbeLine.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatLine2D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade egaProbeLine)
    {
        return t.LerpLine2D(
            blade1.DecodeIpnsFlat.Flat(egaProbeLine),
            blade2.DecodeIpnsFlat.Flat(egaProbeLine)
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpLine3D(
            blade1.DecodeIpnsFlat.Flat(),
            blade2.DecodeIpnsFlat.Flat()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector3D egaProbeLine)
    {
        return t.LerpLine3D(
            blade1.DecodeIpnsFlat.Flat(egaProbeLine.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeIpnsFlat.Flat(egaProbeLine.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatLine3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade egaProbeLine)
    {
        return t.LerpLine3D(
            blade1.DecodeIpnsFlat.Flat(egaProbeLine),
            blade2.DecodeIpnsFlat.Flat(egaProbeLine)
        ).EncodeAsIpnsBlade();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2)
    {
        return t.LerpPlane3D(
            blade1.DecodeIpnsFlat.Flat(),
            blade2.DecodeIpnsFlat.Flat()
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, LinFloat64Vector3D egaProbePlane)
    {
        return t.LerpPlane3D(
            blade1.DecodeIpnsFlat.Flat(egaProbePlane.EncodeVGaVector(blade1.GeometricSpace)),
            blade2.DecodeIpnsFlat.Flat(egaProbePlane.EncodeVGaVector(blade1.GeometricSpace))
        ).EncodeAsIpnsBlade();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalBlade LerpIpnsFlatPlane3D(this double t, Float64ConformalBlade blade1, Float64ConformalBlade blade2, Float64ConformalBlade egaProbePlane)
    {
        return t.LerpPlane3D(
            blade1.DecodeIpnsFlat.Flat(egaProbePlane),
            blade2.DecodeIpnsFlat.Flat(egaProbePlane)
        ).EncodeAsIpnsBlade();
    }
}