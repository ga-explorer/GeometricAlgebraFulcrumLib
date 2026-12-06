using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

public sealed class Float64ConformalBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    public Float64ConformalVGaDirectionBladeDecoder VGaDirection 
        => field ??= new Float64ConformalVGaDirectionBladeDecoder(Blade);

    public Float64ConformalPGaFlatBladeDecoder PGaFlat 
        => field ??= new Float64ConformalPGaFlatBladeDecoder(Blade);

    public Float64ConformalIpnsDirectionBladeDecoder IpnsDirection 
        => field ??= new Float64ConformalIpnsDirectionBladeDecoder(Blade);

    public Float64ConformalIpnsTangentBladeDecoder IpnsTangent 
        => field ??= new Float64ConformalIpnsTangentBladeDecoder(Blade);

    public Float64ConformalIpnsFlatBladeDecoder IpnsFlat 
        => field ??= new Float64ConformalIpnsFlatBladeDecoder(Blade);

    public Float64ConformalIpnsRoundBladeDecoder IpnsRound 
        => field ??= new Float64ConformalIpnsRoundBladeDecoder(Blade);

    public Float64ConformalOpnsDirectionBladeDecoder OpnsDirection 
        => field ??= new Float64ConformalOpnsDirectionBladeDecoder(Blade);

    public Float64ConformalOpnsTangentBladeDecoder OpnsTangent 
        => field ??= new Float64ConformalOpnsTangentBladeDecoder(Blade);

    public Float64ConformalOpnsFlatBladeDecoder OpnsFlat 
        => field ??= new Float64ConformalOpnsFlatBladeDecoder(Blade);

    public Float64ConformalOpnsRoundBladeDecoder OpnsRound 
        => field ??= new Float64ConformalOpnsRoundBladeDecoder(Blade);


    internal Float64ConformalBladeDecoder(Float64ConformalBlade blade) 
        : base(blade)
    {
    }
    
    
    public Float64ConformalElement Element(Float64ConformalElementSpecs specs)
    {
        return Element(
            Blade.GeometricSpace.ZeroVectorBlade,
            specs
        );
    }

    public Float64ConformalElement Element(Float64ConformalBlade vgaProbePoint, Float64ConformalElementSpecs specs)
    {
        if (specs.Encoding == CGaBladeEncoding.VGa)
            return specs.Kind switch
            {
                CGaBladeKind.Direction =>
                    Blade.DecodeVGaDirection.Element(),

                _ => throw new InvalidOperationException()
            };

        if (specs.Encoding == CGaBladeEncoding.PGa)
            return specs.Kind switch
            {
                CGaBladeKind.Flat =>
                    Blade.DecodePGaFlat.Flat(vgaProbePoint),

                _ => throw new InvalidOperationException()
            };

        if (specs.Encoding == CGaBladeEncoding.Opns)
            return specs.Kind switch
            {
                CGaBladeKind.Direction =>
                    Blade.DecodeOpnsDirection.Direction(),

                CGaBladeKind.Tangent =>
                    Blade.DecodeOpnsTangent.Tangent(),

                CGaBladeKind.Flat =>
                    Blade.DecodeOpnsFlat.Flat(vgaProbePoint),

                CGaBladeKind.Round =>
                    Blade.DecodeOpnsRound.Round(),

                _ => throw new InvalidOperationException()
            };

        if (specs.Encoding == CGaBladeEncoding.Ipns)
            return specs.Kind switch
            {
                CGaBladeKind.Direction =>
                    Blade.DecodeIpnsDirection.Direction(),

                CGaBladeKind.Tangent =>
                    Blade.DecodeIpnsTangent.Tangent(),

                CGaBladeKind.Flat =>
                    Blade.DecodeIpnsFlat.Flat(vgaProbePoint),

                CGaBladeKind.Round =>
                    Blade.DecodeIpnsRound.Round(),

                _ => throw new InvalidOperationException()
            };

        throw new InvalidOperationException();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement IpnsElement()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                Blade.DecodeIpnsDirection.Direction(),

            CGaBladeKind.Tangent =>
                Blade.DecodeIpnsTangent.Tangent(),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? Blade.DecodeOpnsFlat.Flat()
                    : Blade.DecodeIpnsFlat.Flat(),

            CGaBladeKind.Round =>
                Blade.DecodeIpnsRound.Round(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double IpnsElementWeight()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                Blade.DecodeIpnsDirection.Weight(),

            CGaBladeKind.Tangent =>
                Blade.DecodeIpnsTangent.Weight(),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? Blade.DecodeOpnsFlat.Weight()
                    : Blade.DecodeIpnsFlat.Weight(),

            CGaBladeKind.Round =>
                Blade.DecodeIpnsRound.Weight(),

            _ => throw new InvalidOperationException()
        };
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade IpnsElementAttitude()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                Blade.Decode.IpnsDirection.Attitude(),

            CGaBladeKind.Tangent =>
                Blade.Decode.IpnsTangent.Attitude(),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? Blade.Decode.OpnsFlat.Attitude()
                    : Blade.Decode.IpnsFlat.Attitude(),

            CGaBladeKind.Round =>
                Blade.Decode.IpnsRound.Attitude(),

            _ => throw new InvalidOperationException()
        };
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade IpnsElementAttitudeNormal()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                Blade.Decode.IpnsDirection.AttitudeNormal(),

            CGaBladeKind.Tangent =>
                Blade.Decode.IpnsTangent.AttitudeNormal(),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? Blade.Decode.OpnsFlat.AttitudeNormal()
                    : Blade.Decode.IpnsFlat.AttitudeNormal(),

            CGaBladeKind.Round =>
                Blade.Decode.IpnsRound.AttitudeNormal(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade IpnsElementPosition()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                Blade.GeometricSpace.ZeroVectorBlade,

            CGaBladeKind.Tangent =>
                Blade.Decode.IpnsTangent.Position(),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? Blade.Decode.OpnsFlat.Position()
                    : Blade.Decode.IpnsFlat.Position(),

            CGaBladeKind.Round =>
                Blade.Decode.IpnsRound.Center(),

            _ => throw new InvalidOperationException()
        };
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement OpnsElement()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                Blade.DecodeOpnsDirection.Direction(),

            CGaBladeKind.Tangent =>
                Blade.DecodeOpnsTangent.Tangent(),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? Blade.DecodeOpnsFlat.Flat()
                    : Blade.DecodeIpnsFlat.Flat(),

            CGaBladeKind.Round =>
                Blade.DecodeOpnsRound.Round(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double OpnsElementWeight()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                Blade.DecodeOpnsDirection.Weight(),

            CGaBladeKind.Tangent =>
                Blade.DecodeOpnsTangent.Weight(),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? Blade.DecodeOpnsFlat.Weight()
                    : Blade.DecodeIpnsFlat.Weight(),

            CGaBladeKind.Round =>
                Blade.DecodeOpnsRound.Weight(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade OpnsElementAttitude()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                Blade.DecodeOpnsDirection.Attitude(),

            CGaBladeKind.Tangent =>
                Blade.DecodeOpnsTangent.Attitude(),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? Blade.DecodeOpnsFlat.Attitude()
                    : Blade.DecodeIpnsFlat.Attitude(),

            CGaBladeKind.Round =>
                Blade.DecodeOpnsRound.Attitude(),

            _ => throw new InvalidOperationException()
        };
    }

    
}