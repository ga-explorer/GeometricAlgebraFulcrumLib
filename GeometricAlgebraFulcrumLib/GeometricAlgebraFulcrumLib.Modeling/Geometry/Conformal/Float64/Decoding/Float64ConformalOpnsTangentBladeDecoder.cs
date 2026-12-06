using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using MathNet.Numerics.LinearAlgebra;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

using RealVector = Vector<double>;

public sealed class Float64ConformalOpnsTangentBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    internal Float64ConformalOpnsTangentBladeDecoder(Float64ConformalBlade blade)
        : base(blade)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent Tangent()
    {
        return new Float64ConformalTangent(
            GeometricSpace,
            SubspaceDecoder.DecodeOpnsTangent(SubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Weight()
    {
        return SubspaceDecoder.DecodeOpnsTangentWeight(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Attitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeOpnsTangentCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeOpnsTangentVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeOpnsTangentCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade AttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeOpnsTangentCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeOpnsTangentVGaNormal(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeOpnsTangentCGaNormal(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector()
    {
        return SubspaceDecoder.DecodeOpnsTangentCenter(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position()
    {
        return GeometricSpace.EncodeVGa.Vector(
            SubspaceDecoder.DecodeOpnsTangentCenter(SubspaceBase)
        );
    }
}