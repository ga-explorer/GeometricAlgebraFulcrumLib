using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

using RealVector = Vector<double>;

public sealed class Float64ConformalPGaFlatBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    public CanonicalSubspace IpnsSubspaceBase
    {
        get
        {
            field ??= Blade.PGaToIpns().MinkowskiSubspaceBase;

            return field;
        }
    }


    internal Float64ConformalPGaFlatBladeDecoder(Float64ConformalBlade blade) 
        : base(blade)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D Point2D()
    {
        Blade.GeometricSpace.ValidateIs4D();

        var hgaPoint =
            Blade.PGaDual();

        var s = 1d / hgaPoint.VectorEoScalar();

        //Debug.Assert(IsValidHGaPoint(hgaPoint));

        return LinFloat64Vector2D.Create(
            hgaPoint.MinkowskiVector[0] * s,
            hgaPoint.MinkowskiVector[1] * s
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D Point3D()
    {
        Blade.GeometricSpace.ValidateIs5D();

        var hgaPoint =
            Blade.PGaDual();

        var s = 1d / hgaPoint.VectorEoScalar();

        //Debug.Assert(IsValidHGaPoint(hgaPoint));

        return LinFloat64Vector3D.Create(
            hgaPoint.MinkowskiVector[0] * s,
            hgaPoint.MinkowskiVector[1] * s,
            hgaPoint.MinkowskiVector[2] * s
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector4D Point4D()
    {
        Blade.GeometricSpace.ValidateIs6D();

        var hgaPoint =
            Blade.PGaDual();

        var s = 1d / hgaPoint.VectorEoScalar();

        //Debug.Assert(IsValidHGaPoint(hgaPoint));

        return LinFloat64Vector4D.Create(
            hgaPoint.MinkowskiVector[0] * s,
            hgaPoint.MinkowskiVector[1] * s,
            hgaPoint.MinkowskiVector[2] * s,
            hgaPoint.MinkowskiVector[3] * s
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector PointNd()
    {
        var hgaPoint =
            Blade.PGaDual();

        var s = 1d / hgaPoint.VectorEoScalar();

        //Debug.Assert(IsValidHGaPoint(hgaPoint));

        return hgaPoint.MinkowskiVector.ToVectorNd() * s;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector Point()
    {
        var hgaPoint =
            Blade.PGaDual();

        var s = 1d / hgaPoint.VectorEoScalar();

        //Debug.Assert(IsValidHGaPoint(hgaPoint));

        return hgaPoint.MinkowskiVector * s;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Line2D()
    {
        Blade.GeometricSpace.ValidateIs4D();

        return HyperPlane();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Line2D(LinFloat64Vector2D vgaProbePoint)
    {
        Blade.GeometricSpace.ValidateIs4D();

        return HyperPlane(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Plane3D()
    {
        Blade.GeometricSpace.ValidateIs5D();

        return HyperPlane();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Plane3D(LinFloat64Vector3D vgaProbePoint)
    {
        Blade.GeometricSpace.ValidateIs5D();

        return HyperPlane(vgaProbePoint.ToMathNetVector());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat HyperPlane()
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            SubspaceDecoder.DecodeIpnsHyperPlane(IpnsSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat HyperPlane(LinFloat64Vector2D vgaProbePoint)
    {
        return HyperPlane(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat HyperPlane(LinFloat64Vector3D vgaProbePoint)
    {
        return HyperPlane(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat HyperPlane(LinFloat64Vector4D vgaProbePoint)
    {
        return HyperPlane(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat HyperPlane(LinFloat64Vector vgaProbePoint)
    {
        return HyperPlane(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat HyperPlane(RealVector vgaProbePoint)
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            SubspaceDecoder.DecodeIpnsHyperPlane(IpnsSubspaceBase, vgaProbePoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat HyperPlane(EuclideanSubspace vgaProbePoint)
    {
        return HyperPlane(vgaProbePoint.ToVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat HyperPlane(Float64ConformalBlade vgaProbePoint)
    {
        return HyperPlane(vgaProbePoint.DecodeVGaDirection.Vector());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat()
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            SubspaceDecoder.DecodeIpnsFlat(IpnsSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(LinFloat64Vector2D vgaProbePoint)
    {
        Blade.GeometricSpace.ValidateIs4D();

        return Flat(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(LinFloat64Vector3D vgaProbePoint)
    {
        Blade.GeometricSpace.ValidateIs5D();

        return Flat(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(LinFloat64Vector4D vgaProbePoint)
    {
        Blade.GeometricSpace.ValidateIs6D();

        return Flat(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(LinFloat64Vector vgaProbePoint)
    {
        return Flat(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(RealVector vgaProbePoint)
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            SubspaceDecoder.DecodeIpnsFlat(IpnsSubspaceBase, vgaProbePoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(EuclideanSubspace vgaProbePoint)
    {
        return Flat(vgaProbePoint.ToVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(Float64ConformalBlade vgaProbePoint)
    {
        return Flat(vgaProbePoint.DecodeVGaDirection.Vector());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double HyperPlaneWeight()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneWeight(IpnsSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Weight()
    {
        return SubspaceDecoder.DecodeIpnsFlatWeight(IpnsSubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlaneAttitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsHyperPlaneCGaAttitude(IpnsSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace HyperPlaneAttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneVGaAttitude(IpnsSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace HyperPlaneAttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCGaAttitude(IpnsSubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlaneAttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsHyperPlaneCGaNormal(IpnsSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace HyperPlaneAttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneVGaAttitude(IpnsSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace HyperPlaneAttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCGaAttitude(IpnsSubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Attitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsFlatCGaAttitude(IpnsSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsFlatVGaAttitude(IpnsSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsFlatCGaAttitude(IpnsSubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade AttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsFlatCGaNormal(IpnsSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsFlatVGaNormal(IpnsSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsFlatCGaNormal(IpnsSubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(IpnsSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector2D(LinFloat64Vector2D vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(
            IpnsSubspaceBase,
            vgaProbePoint.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector3D(LinFloat64Vector3D vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(
            IpnsSubspaceBase,
            vgaProbePoint.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector4D(LinFloat64Vector4D vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(
            IpnsSubspaceBase,
            vgaProbePoint.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVectorNd(LinFloat64Vector vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(
            IpnsSubspaceBase,
            vgaProbePoint.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector(RealVector vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(IpnsSubspaceBase, vgaProbePoint);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector(EuclideanSubspace vgaProbePoint)
    {
        return HyperPlanePositionVector(vgaProbePoint.ToVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector(Float64ConformalBlade vgaProbePoint)
    {
        return HyperPlanePositionVector(vgaProbePoint.DecodeVGaDirection.Vector());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlanePosition()
    {
        return GeometricSpace.Encode.VGa.Blade(
            SubspaceDecoder.DecodeIpnsHyperPlaneCenter(IpnsSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlanePosition(LinFloat64Vector2D vgaProbePoint)
    {
        Blade.GeometricSpace.ValidateIs4D();

        return HyperPlanePosition(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlanePosition(LinFloat64Vector3D vgaProbePoint)
    {
        Blade.GeometricSpace.ValidateIs5D();

        return HyperPlanePosition(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlanePosition(LinFloat64Vector4D vgaProbePoint)
    {
        Blade.GeometricSpace.ValidateIs6D();

        return HyperPlanePosition(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlanePosition(LinFloat64Vector vgaProbePoint)
    {
        return HyperPlanePosition(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlanePosition(RealVector vgaProbePoint)
    {
        return GeometricSpace.Encode.VGa.Blade(
            SubspaceDecoder.DecodeIpnsHyperPlaneCenter(IpnsSubspaceBase, vgaProbePoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlanePosition(EuclideanSubspace vgaProbePoint)
    {
        return HyperPlanePosition(vgaProbePoint.ToVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlanePosition(Float64ConformalBlade vgaProbePoint)
    {
        return HyperPlanePosition(vgaProbePoint.DecodeVGaDirection.Vector());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector()
    {
        return SubspaceDecoder.DecodeIpnsFlatCenter(IpnsSubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector(LinFloat64Vector2D vgaProbePoint)
    {
        return PositionVector(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector(LinFloat64Vector3D vgaProbePoint)
    {
        return PositionVector(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector(LinFloat64Vector4D vgaProbePoint)
    {
        return PositionVector(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector(LinFloat64Vector vgaProbePoint)
    {
        return PositionVector(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector(RealVector vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsFlatCenter(IpnsSubspaceBase, vgaProbePoint);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector(EuclideanSubspace vgaProbePoint)
    {
        return PositionVector(vgaProbePoint.ToVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionVector(Float64ConformalBlade vgaProbePoint)
    {
        return PositionVector(vgaProbePoint.DecodeVGaDirection.Vector());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position()
    {
        return GeometricSpace.EncodeVGa.Vector(
            SubspaceDecoder.DecodeIpnsFlatCenter(IpnsSubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position(LinFloat64Vector2D vgaProbePoint)
    {
        return Position(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position(LinFloat64Vector3D vgaProbePoint)
    {
        return Position(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position(LinFloat64Vector4D vgaProbePoint)
    {
        return Position(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position(LinFloat64Vector vgaProbePoint)
    {
        return Position(vgaProbePoint.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position(RealVector vgaProbePoint)
    {
        return GeometricSpace.EncodeVGa.Vector(
            SubspaceDecoder.DecodeIpnsFlatCenter(IpnsSubspaceBase, vgaProbePoint)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position(EuclideanSubspace vgaProbePoint)
    {
        return Position(vgaProbePoint.ToVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Position(Float64ConformalBlade vgaProbePoint)
    {
        return Position(vgaProbePoint.DecodeVGaDirection.Vector());
    }

}