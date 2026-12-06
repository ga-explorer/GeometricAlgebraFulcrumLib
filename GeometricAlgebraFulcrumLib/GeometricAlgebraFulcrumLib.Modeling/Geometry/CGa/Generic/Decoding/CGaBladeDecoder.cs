using GeometricAlgebraFulcrumLib.Algebra.Scalars.Generic;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic.Elements;
using System.Runtime.CompilerServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Generic.Decoding;

public sealed class CGaBladeDecoder<T> :
    CGaBladeDecoderBase<T>
{
    public CGaVGaDirectionBladeDecoder<T> VGaDirection 
        => field ??= new CGaVGaDirectionBladeDecoder<T>(Blade);

    public CGaPGaFlatBladeDecoder<T> PGaFlat 
        => field ??= new CGaPGaFlatBladeDecoder<T>(Blade);

    public CGaIpnsDirectionBladeDecoder<T> IpnsDirection 
        => field ??= new CGaIpnsDirectionBladeDecoder<T>(Blade);

    public CGaIpnsTangentBladeDecoder<T> IpnsTangent 
        => field ??= new CGaIpnsTangentBladeDecoder<T>(Blade);

    public CGaIpnsFlatBladeDecoder<T> IpnsFlat 
        => field ??= new CGaIpnsFlatBladeDecoder<T>(Blade);

    public CGaIpnsRoundBladeDecoder<T> IpnsRound 
        => field ??= new CGaIpnsRoundBladeDecoder<T>(Blade);

    public CGaOpnsDirectionBladeDecoder<T> OpnsDirection 
        => field ??= new CGaOpnsDirectionBladeDecoder<T>(Blade);

    public CGaOpnsTangentBladeDecoder<T> OpnsTangent 
        => field ??= new CGaOpnsTangentBladeDecoder<T>(Blade);

    public CGaOpnsFlatBladeDecoder<T> OpnsFlat 
        => field ??= new CGaOpnsFlatBladeDecoder<T>(Blade);

    public CGaOpnsRoundBladeDecoder<T> OpnsRound 
        => field ??= new CGaOpnsRoundBladeDecoder<T>(Blade);


    internal CGaBladeDecoder(CGaBlade<T> blade) 
        : base(blade)
    {
    }


    
    public CGaElement<T> Element(CGaElementSpecs<T> specs)
    {
        return Element(
            Blade.GeometricSpace.ZeroVectorBlade,
            specs
        );
    }

    public CGaElement<T> Element(CGaBlade<T> vgaProbePoint, CGaElementSpecs<T> specs)
    {
        if (specs.Encoding == CGaElementEncoding.VGa)
            return specs.Kind switch
            {
                CGaElementKind.Direction =>
                    Blade.Decode.VGaDirection.Direction(),

                _ => throw new InvalidOperationException()
            };

        if (specs.Encoding == CGaElementEncoding.PGa)
            return specs.Kind switch
            {
                CGaElementKind.Flat =>
                    Blade.Decode.PGaFlat.Element(vgaProbePoint),

                _ => throw new InvalidOperationException()
            };

        if (specs.Encoding == CGaElementEncoding.Opns)
            return specs.Kind switch
            {
                CGaElementKind.Direction =>
                    Blade.Decode.OpnsDirection.Element(vgaProbePoint),

                CGaElementKind.Tangent =>
                    Blade.Decode.OpnsTangent.Element(vgaProbePoint),

                CGaElementKind.Flat =>
                    Blade.Decode.OpnsFlat.Element(vgaProbePoint),

                CGaElementKind.Round =>
                    Blade.Decode.OpnsRound.Element(vgaProbePoint),

                _ => throw new InvalidOperationException()
            };

        if (specs.Encoding == CGaElementEncoding.Ipns)
            return specs.Kind switch
            {
                CGaElementKind.Direction =>
                    Blade.Decode.IpnsDirection.Element(vgaProbePoint),

                CGaElementKind.Tangent =>
                    Blade.Decode.IpnsTangent.Element(vgaProbePoint),

                CGaElementKind.Flat =>
                    Blade.Decode.IpnsFlat.Element(vgaProbePoint),

                CGaElementKind.Round =>
                    Blade.Decode.IpnsRound.Element(vgaProbePoint),

                _ => throw new InvalidOperationException()
            };

        throw new InvalidOperationException();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaElement<T> IpnsElement()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaElementKind.Direction =>
                Blade.Decode.IpnsDirection.Element(),

            CGaElementKind.Tangent =>
                Blade.Decode.IpnsTangent.Element(),

            CGaElementKind.Flat =>
                specs.Encoding == CGaElementEncoding.Opns
                    ? Blade.Decode.OpnsFlat.Element()
                    : Blade.Decode.IpnsFlat.Element(),

            CGaElementKind.Round =>
                Blade.Decode.IpnsRound.Element(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Scalar<T> IpnsElementWeight()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaElementKind.Direction =>
                Blade.Decode.IpnsDirection.Weight(),

            CGaElementKind.Tangent =>
                Blade.Decode.IpnsTangent.Weight(),

            CGaElementKind.Flat =>
                specs.Encoding == CGaElementEncoding.Opns
                    ? Blade.Decode.OpnsFlat.Weight()
                    : Blade.Decode.IpnsFlat.Weight(),

            CGaElementKind.Round =>
                Blade.Decode.IpnsRound.Weight(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaBlade<T> IpnsElementVGaDirection()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaElementKind.Direction =>
                Blade.Decode.IpnsDirection.VGaDirectionAsBlade(),

            CGaElementKind.Tangent =>
                Blade.Decode.IpnsTangent.VGaDirection(),

            CGaElementKind.Flat =>
                specs.Encoding == CGaElementEncoding.Opns
                    ? Blade.Decode.OpnsFlat.VGaDirection()
                    : Blade.Decode.IpnsFlat.VGaDirection(),

            CGaElementKind.Round =>
                Blade.Decode.IpnsRound.VGaDirection(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaBlade<T> IpnsElementVGaDirectionNormal()
    {
        return IpnsElementVGaDirection().VGaNormal();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaBlade<T> IpnsElementVGaPosition()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaElementKind.Direction =>
                Blade.GeometricSpace.ZeroVectorBlade,

            CGaElementKind.Tangent =>
                Blade.Decode.IpnsTangent.VGaPosition(),

            CGaElementKind.Flat =>
                specs.Encoding == CGaElementEncoding.Opns
                    ? Blade.Decode.OpnsFlat.VGaPosition()
                    : Blade.Decode.IpnsFlat.VGaPosition(),

            CGaElementKind.Round =>
                Blade.Decode.IpnsRound.VGaCenter(),

            _ => throw new InvalidOperationException()
        };
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaElement<T> OpnsElement()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaElementKind.Direction =>
                Blade.Decode.OpnsDirection.Element(),

            CGaElementKind.Tangent =>
                Blade.Decode.OpnsTangent.Element(),

            CGaElementKind.Flat =>
                specs.Encoding == CGaElementEncoding.Opns
                    ? Blade.Decode.OpnsFlat.Element()
                    : Blade.Decode.IpnsFlat.Element(),

            CGaElementKind.Round =>
                Blade.Decode.OpnsRound.Element(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Scalar<T> OpnsElementWeight()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaElementKind.Direction =>
                Blade.Decode.OpnsDirection.Weight(),

            CGaElementKind.Tangent =>
                Blade.Decode.OpnsTangent.Weight(),

            CGaElementKind.Flat =>
                specs.Encoding == CGaElementEncoding.Opns
                    ? Blade.Decode.OpnsFlat.Weight()
                    : Blade.Decode.IpnsFlat.Weight(),

            CGaElementKind.Round =>
                Blade.Decode.OpnsRound.Weight(),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaBlade<T> OpnsElementVGaDirectionAsBlade()
    {
        var specs =
            Blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaElementKind.Direction =>
                Blade.Decode.OpnsDirection.VGaDirectionAsBlade(),

            CGaElementKind.Tangent =>
                Blade.Decode.OpnsTangent.VGaDirection(),

            CGaElementKind.Flat =>
                specs.Encoding == CGaElementEncoding.Opns
                    ? Blade.Decode.OpnsFlat.VGaDirection()
                    : Blade.Decode.IpnsFlat.VGaDirection(),

            CGaElementKind.Round =>
                Blade.Decode.OpnsRound.VGaDirection(),

            _ => throw new InvalidOperationException()
        };
    }

}