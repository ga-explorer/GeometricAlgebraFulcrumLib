using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using SixLabors.ImageSharp;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;

public static class Float64ConformalVisualizerUtils
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawElement(this Float64ConformalElement element, Color color)
    {
        return element switch
        {
            Float64ConformalDirection direction =>
                element.Visualizer.DrawDirection(color, direction),

            Float64ConformalTangent tangent =>
                element.Visualizer.DrawTangent(color, tangent),

            Float64ConformalFlat flat =>
                element.Visualizer.DrawFlat(color, flat),

            Float64ConformalRound round =>
                element.Visualizer.DrawRound(color, round),

            _ => throw new InvalidOperationException()

        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawDirection(this Float64ConformalDirection element, Color color)
    {
        return element.Visualizer.DrawDirection(color, element);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawTangent(this Float64ConformalTangent element, Color color)
    {
        return element.Visualizer.DrawTangent(color, element);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawFlat(this Float64ConformalFlat element, Color color)
    {
        return element.Visualizer.DrawFlat(color, element);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawRound(this Float64ConformalRound element, Color color)
    {
        return element.Visualizer.DrawRound(color, element);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawPGaFlat(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawFlat(
            color,
            blade.DecodePGaFlat.Flat()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawPGaFlat(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawFlat(
    //        color,
    //        blade.DecodePGaFlat.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawPGaFlat(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawFlat(
            color,
            blade.DecodePGaFlat.Flat()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawPGaFlat(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawFlat(
    //        color,
    //        blade.DecodePGaFlat.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawPGaFlat(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawFlat(
    //        color,
    //        blade.DecodePGaFlat.Element()
    //    );
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsBlade(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        var specs =
            blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                visualizer.DrawOpnsDirection(blade, color),

            CGaBladeKind.Tangent =>
                visualizer.DrawOpnsTangent(blade, color),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? visualizer.DrawOpnsFlat(blade, color)
                    : visualizer.DrawIpnsFlat(blade, color),

            CGaBladeKind.Round =>
                visualizer.DrawOpnsRound(blade, color),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsBlade(this Float64ConformalBlade blade, Color color)
    {
        var specs =
            blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                blade.DrawOpnsDirection(color),

            CGaBladeKind.Tangent =>
                blade.DrawOpnsTangent(color),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? blade.DrawOpnsFlat(color)
                    : blade.DrawIpnsFlat(color),

            CGaBladeKind.Round =>
                blade.DrawOpnsRound(color),

            _ => throw new InvalidOperationException()
        };
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsDirection(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawDirection(
            color,
            blade.DecodeOpnsDirection.Direction()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsDirection(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return visualizer.DrawDirection(
    //        color,
    //        blade.DecodeOpnsDirection.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsDirection(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawDirection(
    //        color,
    //        blade.DecodeOpnsDirection.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsDirection(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawDirection(
            color,
            blade.DecodeOpnsDirection.Direction()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsDirection(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawDirection(
    //        color,
    //        blade.DecodeOpnsDirection.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsDirection(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawDirection(
    //        color,
    //        blade.DecodeOpnsDirection.Element()
    //    );
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsTangent(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawTangent(
            color,
            blade.DecodeOpnsTangent.Tangent()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsTangent(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return visualizer.DrawTangent(
    //        color,
    //        blade.DecodeOpnsTangent.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsTangent(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawTangent(
    //        color,
    //        blade.DecodeOpnsTangent.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsTangent(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawTangent(
            color,
            blade.DecodeOpnsTangent.Tangent()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsTangent(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawTangent(
    //        color,
    //        blade.DecodeOpnsTangent.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsTangent(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawTangent(
    //        color,
    //        blade.DecodeOpnsTangent.Element()
    //    );
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsFlat(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawFlat(
            color,
            blade.DecodeOpnsFlat.Flat()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsFlat(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return visualizer.DrawFlat(
    //        color,
    //        blade.DecodeOpnsFlat.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsFlat(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawFlat(
    //        color,
    //        blade.DecodeOpnsFlat.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsFlat(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawFlat(
            color,
            blade.DecodeOpnsFlat.Flat()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsFlat(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawFlat(
    //        color,
    //        blade.DecodeOpnsFlat.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsFlat(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawFlat(
    //        color,
    //        blade.DecodeOpnsFlat.Element()
    //    );
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsRound(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawRound(
            color,
            blade.DecodeOpnsRound.Round()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsRound(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return visualizer.DrawRound(
    //        color,
    //        blade.DecodeOpnsRound.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsRound(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawRound(
    //        color,
    //        blade.DecodeOpnsRound.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawOpnsRound(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawRound(
            color,
            blade.DecodeOpnsRound.Round()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsRound(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawRound(
    //        color,
    //        blade.DecodeOpnsRound.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawOpnsRound(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawRound(
    //        color,
    //        blade.DecodeOpnsRound.Element()
    //    );
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsBlade(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        var specs =
            blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                visualizer.DrawIpnsDirection(blade, color),

            CGaBladeKind.Tangent =>
                visualizer.DrawIpnsTangent(blade, color),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? visualizer.DrawOpnsFlat(blade, color)
                    : visualizer.DrawIpnsFlat(blade, color),

            CGaBladeKind.Round =>
                visualizer.DrawIpnsRound(blade, color),

            _ => throw new InvalidOperationException()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsBlade(this Float64ConformalBlade blade, Color color)
    {
        var specs =
            blade.GetElementSpecs();

        return specs.Kind switch
        {
            CGaBladeKind.Direction =>
                blade.DrawIpnsDirection(color),

            CGaBladeKind.Tangent =>
                blade.DrawIpnsTangent(color),

            CGaBladeKind.Flat =>
                specs.Encoding == CGaBladeEncoding.Opns
                    ? blade.DrawOpnsFlat(color)
                    : blade.DrawIpnsFlat(color),

            CGaBladeKind.Round =>
                blade.DrawIpnsRound(color),

            _ => throw new InvalidOperationException()
        };
    }


    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawBlade(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    if (blade.Specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.PGa)
    //    {
    //        return blade.Specs.Kind switch
    //        {
    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Flat =>
    //                blade.DrawPGaFlat(color),

    //            _ => blade.Visualizer
    //        };
    //    }

    //    if (blade.Specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.Opns)
    //    {
    //        return blade.Specs.Kind switch
    //        {
    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Direction =>
    //                blade.DrawOpnsDirection(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Tangent =>
    //                blade.DrawOpnsTangent(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Flat =>
    //                blade.DrawOpnsFlat(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Round =>
    //                blade.DrawOpnsRound(color),

    //            _ => blade.Visualizer
    //        };
    //    }

    //    if (blade.Specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.Ipns)
    //    {
    //        return blade.Specs.Kind switch
    //        {
    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Direction =>
    //                blade.DrawIpnsDirection(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Tangent =>
    //                blade.DrawIpnsTangent(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Flat =>
    //                blade.DrawIpnsFlat(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Round =>
    //                blade.DrawIpnsRound(color),

    //            _ => blade.Visualizer
    //        };
    //    }

    //    return blade.Visualizer;
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawBlade(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    if (blade.Specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.PGa)
    //    {
    //        return blade.Specs.Kind switch
    //        {
    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Flat =>
    //                blade.DrawPGaFlat(color),

    //            _ => blade.Visualizer
    //        };
    //    }

    //    if (blade.Specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.Opns)
    //    {
    //        return blade.Specs.Kind switch
    //        {
    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Direction =>
    //                blade.DrawOpnsDirection(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Tangent =>
    //                blade.DrawOpnsTangent(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Flat =>
    //                blade.DrawOpnsFlat(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Round =>
    //                blade.DrawOpnsRound(color),

    //            _ => blade.Visualizer
    //        };
    //    }

    //    if (blade.Specs.Encoding == DiagonalCGaSubspaceDecoder.SubspaceEncoding.Ipns)
    //    {
    //        return blade.Specs.Kind switch
    //        {
    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Direction =>
    //                blade.DrawIpnsDirection(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Tangent =>
    //                blade.DrawIpnsTangent(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Flat =>
    //                blade.DrawIpnsFlat(color),

    //            DiagonalCGaSubspaceDecoder.SubspaceKind.Round =>
    //                blade.DrawIpnsRound(color),

    //            _ => blade.Visualizer
    //        };
    //    }

    //    return blade.Visualizer;
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsDirection(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawDirection(
            color,
            blade.DecodeIpnsDirection.Direction()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsDirection(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return visualizer.DrawDirection(
    //        color,
    //        blade.DecodeIpnsDirection.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsDirection(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawDirection(
    //        color,
    //        blade.DecodeIpnsDirection.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsDirection(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawDirection(
            color,
            blade.DecodeIpnsDirection.Direction()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsDirection(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawDirection(
    //        color,
    //        blade.DecodeIpnsDirection.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsDirection(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawDirection(
    //        color,
    //        blade.DecodeIpnsDirection.Element()
    //    );
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsTangent(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawTangent(
            color,
            blade.DecodeIpnsTangent.Tangent()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsTangent(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return visualizer.DrawTangent(
    //        color,
    //        blade.DecodeIpnsTangent.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsTangent(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawTangent(
    //        color,
    //        blade.DecodeIpnsTangent.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsTangent(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawTangent(
            color,
            blade.DecodeIpnsTangent.Tangent()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsTangent(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawTangent(
    //        color,
    //        blade.DecodeIpnsTangent.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsTangent(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawTangent(
    //        color,
    //        blade.DecodeIpnsTangent.Element()
    //    );
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsFlat(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawFlat(
            color,
            blade.DecodeIpnsFlat.Flat()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsFlat(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return visualizer.DrawFlat(
    //        color,
    //        blade.DecodeIpnsFlat.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsFlat(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawFlat(
    //        color,
    //        blade.DecodeIpnsFlat.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsFlat(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawFlat(
            color,
            blade.DecodeIpnsFlat.Flat()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsFlat(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawFlat(
    //        color,
    //        blade.DecodeIpnsFlat.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsFlat(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawFlat(
    //        color,
    //        blade.DecodeIpnsFlat.Element()
    //    );
    //}


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsRound(this Float64ConformalVisualizer visualizer, Float64ConformalBlade blade, Color color)
    {
        return visualizer.DrawRound(
            color,
            blade.DecodeIpnsRound.Round()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsRound(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return visualizer.DrawRound(
    //        color,
    //        blade.DecodeIpnsRound.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsRound(this Float64ConformalVisualizer visualizer, XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return visualizer.DrawRound(
    //        color,
    //        blade.DecodeIpnsRound.Element()
    //    );
    //}

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Float64ConformalVisualizer DrawIpnsRound(this Float64ConformalBlade blade, Color color)
    {
        return blade.Visualizer.DrawRound(
            color,
            blade.DecodeIpnsRound.Round()
        );
    }

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsRound(this XGaConformalParametricBlade2D blade, Color color)
    //{
    //    return blade.Visualizer.DrawRound(
    //        color,
    //        blade.DecodeIpnsRound.Element()
    //    );
    //}

    //[MethodImpl(MethodImplOptions.AggressiveInlining)]
    //public static Float64ConformalVisualizer DrawIpnsRound(this XGaConformalParametricBlade3D blade, Color color)
    //{
    //    return blade.Visualizer.DrawRound(
    //        color,
    //        blade.DecodeIpnsRound.Element()
    //    );
    //}

}