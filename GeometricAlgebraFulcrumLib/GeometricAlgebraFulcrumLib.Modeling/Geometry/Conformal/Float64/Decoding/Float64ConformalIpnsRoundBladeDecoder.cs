using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using MathNet.Numerics.LinearAlgebra;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

using RealVector = Vector<double>;

public sealed class Float64ConformalIpnsRoundBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    internal Float64ConformalIpnsRoundBladeDecoder(Float64ConformalBlade blade)
        : base(blade)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound Circle2D()
    {
        Blade.GeometricSpace.ValidateIs4D();

        return HyperSphere();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound Sphere3D()
    {
        Blade.GeometricSpace.ValidateIs5D();

        return HyperSphere();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound HyperSphere()
    {
        return new Float64ConformalRound(
            GeometricSpace,
            SubspaceDecoder.DecodeIpnsHyperSphere(SubspaceBase)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound Round()
    {
        return new Float64ConformalRound(
            GeometricSpace,
            SubspaceDecoder.DecodeIpnsRound(SubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double HyperSphereWeight()
    {
        return SubspaceDecoder.DecodeIpnsHyperSphereWeight(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Weight()
    {
        return SubspaceDecoder.DecodeIpnsRoundWeight(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double HyperSphereRadius()
    {
        return SubspaceDecoder.DecodeIpnsHyperSphereSquaredRadius(SubspaceBase).SqrtOfAbs();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double HyperSphereSquaredRadius()
    {
        return SubspaceDecoder.DecodeIpnsHyperSphereSquaredRadius(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Radius()
    {
        return SubspaceDecoder.DecodeIpnsRoundSquaredRadius(SubspaceBase).SqrtOfAbs();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double SquaredRadius()
    {
        return SubspaceDecoder.DecodeIpnsRoundSquaredRadius(SubspaceBase);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphereAttitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsHyperSphereCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace HyperSphereAttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperSphereVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace HyperSphereAttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperSphereCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphereAttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsHyperSphereCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace HyperSphereAttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperSphereVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace HyperSphereAttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperSphereCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Attitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsRoundCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsRoundVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsRoundCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade AttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsRoundCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsRoundVGaNormal(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsRoundCGaNormal(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperSphereCenterVector()
    {
        return SubspaceDecoder.DecodeIpnsHyperSphereCenter(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphereCenter()
    {
        return GeometricSpace.Encode.VGa.Blade(
            SubspaceDecoder.DecodeIpnsHyperSphereCenter(SubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector CenterVector()
    {
        return SubspaceDecoder.DecodeIpnsRoundCenter(SubspaceBase);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Center()
    {
        return GeometricSpace.EncodeVGa.Vector(
            SubspaceDecoder.DecodeIpnsRoundCenter(SubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<LinFloat64Vector2D> PointPairEndPoints2D()
    {
        return PointPairEndPoints().MapItems(p => p.ToVector2D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<LinFloat64Vector3D> PointPairEndPoints3D()
    {
        return PointPairEndPoints().MapItems(p => p.ToVector3D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<LinFloat64Vector4D> PointPairEndPoints4D()
    {
        return PointPairEndPoints().MapItems(p => p.ToVector4D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<LinFloat64Vector> PointPairEndPointsNd()
    {
        return PointPairEndPoints().MapItems(p => p.ToVectorNd());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Pair<RealVector> PointPairEndPoints()
    {
        return SubspaceDecoder.DecodeIpnsRound(SubspaceBase).GetPointPairEndpoints();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (double Weight, LinFloat64Vector2D Center) CircleWeightCenterVector2D()
    {
        Debug.Assert(Blade.IsVector);

        var (weight, centerVector) =
            SubspaceDecoder.DecodeIpnsHyperSphereWeightAndCenter(SubspaceBase);

        return (
            weight,
            centerVector.ToVector2D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (double Weight, LinFloat64Vector3D Center) SphereWeightCenterVector3D()
    {
        Debug.Assert(Blade.IsVector);

        var (weight, centerVector) =
            SubspaceDecoder.DecodeIpnsHyperSphereWeightAndCenter(SubspaceBase);

        return (
            weight,
            centerVector.ToVector3D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (double Weight, Float64ConformalBlade Center) HyperSphereWeightCenter()
    {
        Debug.Assert(Blade.IsVector);

        var (weight, centerVector) =
            SubspaceDecoder.DecodeIpnsHyperSphereWeightAndCenter(SubspaceBase);

        return (
            weight,
            GeometricSpace.EncodeVGa.Vector(centerVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (double Weight, RealVector CenterVector) HyperSphereWeightCenterVector()
    {
        Debug.Assert(Blade.IsVector);

        return SubspaceDecoder.DecodeIpnsHyperSphereWeightAndCenter(SubspaceBase);
    }

}
