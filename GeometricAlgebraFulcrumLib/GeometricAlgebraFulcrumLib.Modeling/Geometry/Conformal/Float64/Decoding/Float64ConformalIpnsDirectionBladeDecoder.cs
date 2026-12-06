using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

public sealed class Float64ConformalIpnsDirectionBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    internal Float64ConformalIpnsDirectionBladeDecoder(Float64ConformalBlade blade) 
        : base(blade)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Weight()
    {
        Debug.Assert(
            Blade.IsCGaDirection()
        );

        return SubspaceDecoder.DecodeIpnsDirectionWeight(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Attitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsDirectionCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeVGaSubspace()
    {
        return SubspaceDecoder.DecodeIpnsDirectionVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeCGaSubspace()
    {
        return SubspaceDecoder.DecodeIpnsDirectionCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade AttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsDirectionCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalVGaSubspace()
    {
        return SubspaceDecoder.DecodeIpnsDirectionVGaNormal(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalCGaSubspace()
    {
        return SubspaceDecoder.DecodeIpnsDirectionCGaNormal(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection Direction()
    {
        Debug.Assert(
            Blade.IsCGaDirection()
        );

        return new Float64ConformalDirection(
            GeometricSpace, 
            SubspaceDecoder.DecodeIpnsDirection(SubspaceBase)
        );
    }

}