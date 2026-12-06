using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using MathNet.Numerics.LinearAlgebra;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

using RealVector = Vector<double>;

public sealed class Float64ConformalIpnsTangentBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    internal Float64ConformalIpnsTangentBladeDecoder(Float64ConformalBlade blade)
        : base(blade)
    {
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent Tangent()
    {
        return new Float64ConformalTangent(
            GeometricSpace,
            SubspaceDecoder.DecodeIpnsTangent(SubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Weight()
    {
        return SubspaceDecoder.DecodeIpnsTangentWeight(SubspaceBase);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Attitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsTangentCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsTangentVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsTangentCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade AttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsTangentCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsTangentVGaNormal(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsTangentCGaNormal(SubspaceBase);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector()
    {
        return SubspaceDecoder.DecodeIpnsTangentCenter(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position()
    {
        return GeometricSpace.EncodeVGa.Vector(
            SubspaceDecoder.DecodeIpnsTangentCenter(SubspaceBase)
        );
    }
}