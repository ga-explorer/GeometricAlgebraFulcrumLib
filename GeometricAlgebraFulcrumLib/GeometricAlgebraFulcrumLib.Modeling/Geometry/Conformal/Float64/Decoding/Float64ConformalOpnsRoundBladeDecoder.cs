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

public sealed class Float64ConformalOpnsRoundBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    internal Float64ConformalOpnsRoundBladeDecoder(Float64ConformalBlade blade)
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
            SubspaceDecoder.DecodeOpnsHyperSphere(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound Round()
    {
        return new Float64ConformalRound(
            GeometricSpace,
            SubspaceDecoder.DecodeOpnsRound(SubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double HyperSphereWeight()
    {
        return SubspaceDecoder.DecodeOpnsHyperSphereWeight(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Weight()
    {
        return SubspaceDecoder.DecodeOpnsRoundWeight(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double HyperSphereRadius()
    {
        return SubspaceDecoder.DecodeOpnsHyperSphereSquaredRadius(SubspaceBase).SqrtOfAbs();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double HyperSphereSquaredRadius()
    {
        return SubspaceDecoder.DecodeOpnsHyperSphereSquaredRadius(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Radius()
    {
        return SubspaceDecoder.DecodeOpnsRoundSquaredRadius(SubspaceBase).SqrtOfAbs();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double SquaredRadius()
    {
        return SubspaceDecoder.DecodeOpnsRoundSquaredRadius(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphereAttitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeOpnsHyperSphereCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace HyperSphereAttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeOpnsHyperSphereVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace HyperSphereAttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeOpnsHyperSphereCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphereAttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeOpnsHyperSphereCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace HyperSphereAttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeOpnsHyperSphereVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace HyperSphereAttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeOpnsHyperSphereCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Attitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeOpnsRoundCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeOpnsRoundVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeOpnsRoundCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade AttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeOpnsRoundCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeOpnsRoundVGaNormal(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeOpnsRoundCGaNormal(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperSphereCenterVector()
    {
        return SubspaceDecoder.DecodeOpnsHyperSphereCenter(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphereCenter()
    {
        return GeometricSpace.Encode.VGa.Blade(
            SubspaceDecoder.DecodeOpnsHyperSphereCenter(SubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector CenterVector()
    {
        return SubspaceDecoder.DecodeOpnsRoundCenter(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Center()
    {
        return GeometricSpace.EncodeVGa.Vector(
            SubspaceDecoder.DecodeOpnsRoundCenter(SubspaceBase)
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
        return SubspaceDecoder.DecodeOpnsRound(SubspaceBase).GetPointPairEndpoints();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (double Weight, LinFloat64Vector2D Center) CircleWeightCenterVector2D()
    {
        Debug.Assert(Blade.IsVector);

        var (weight, centerVector) =
            SubspaceDecoder.DecodeOpnsHyperSphereWeightAndCenter(SubspaceBase);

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
            SubspaceDecoder.DecodeOpnsHyperSphereWeightAndCenter(SubspaceBase);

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
            SubspaceDecoder.DecodeOpnsHyperSphereWeightAndCenter(SubspaceBase);

        return (
            weight,
            GeometricSpace.EncodeVGa.Vector(centerVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public (double Weight, RealVector CenterVector) HyperSphereWeightCenterVector()
    {
        Debug.Assert(Blade.IsVector);

        return SubspaceDecoder.DecodeOpnsHyperSphereWeightAndCenter(SubspaceBase);
    }

}
