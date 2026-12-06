using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

public sealed class Float64ConformalOpnsDirectionBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    internal Float64ConformalOpnsDirectionBladeDecoder(Float64ConformalBlade blade)
        : base(blade)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Weight()
    {
        Debug.Assert(
            Blade.IsCGaDirection()
        );

        return SubspaceDecoder.DecodeOpnsDirectionWeight(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Attitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeOpnsDirectionCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeVGaSubspace()
    {
        return SubspaceDecoder.DecodeOpnsDirectionVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeCGaSubspace()
    {
        return SubspaceDecoder.DecodeOpnsDirectionCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade AttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeOpnsDirectionCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalVGaSubspace()
    {
        return SubspaceDecoder.DecodeOpnsDirectionVGaNormal(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalCGaSubspace()
    {
        return SubspaceDecoder.DecodeOpnsDirectionCGaNormal(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection Direction()
    {
        Debug.Assert(
            Blade.IsCGaDirection()
        );

        return new Float64ConformalDirection(
            GeometricSpace,
            SubspaceDecoder.DecodeOpnsDirection(SubspaceBase)
        );
    }

}