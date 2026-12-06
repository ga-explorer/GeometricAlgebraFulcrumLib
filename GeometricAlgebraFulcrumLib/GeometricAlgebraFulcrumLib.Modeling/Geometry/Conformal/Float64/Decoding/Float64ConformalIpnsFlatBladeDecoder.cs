using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using MathNet.Numerics.LinearAlgebra;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space4D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Decoding;

using RealVector = Vector<double>;

public sealed class Float64ConformalIpnsFlatBladeDecoder :
    Float64ConformalBladeDecoderBase
{
    internal Float64ConformalIpnsFlatBladeDecoder(Float64ConformalBlade blade) 
        : base(blade)
    {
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
            SubspaceDecoder.DecodeIpnsHyperPlane(SubspaceBase)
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
            SubspaceDecoder.DecodeIpnsHyperPlane(SubspaceBase, vgaProbePoint)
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
            SubspaceDecoder.DecodeIpnsFlat(SubspaceBase)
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
            SubspaceDecoder.DecodeIpnsFlat(SubspaceBase, vgaProbePoint)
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
        return SubspaceDecoder.DecodeIpnsHyperPlaneWeight(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double Weight()
    {
        return SubspaceDecoder.DecodeIpnsFlatWeight(SubspaceBase);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlaneAttitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsHyperPlaneCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace HyperPlaneAttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace HyperPlaneAttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlaneAttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsHyperPlaneCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace HyperPlaneAttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace HyperPlaneAttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Attitude()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsFlatCGaAttitude(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsFlatVGaAttitude(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsFlatCGaAttitude(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade AttitudeNormal()
    {
        return GeometricSpace.Blade(
            SubspaceDecoder.DecodeIpnsFlatCGaNormal(SubspaceBase)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalAsEuclideanSubspace()
    {
        return SubspaceDecoder.DecodeIpnsFlatVGaNormal(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalAsMinkowskiSubspace()
    {
        return SubspaceDecoder.DecodeIpnsFlatCGaNormal(SubspaceBase);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector()
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(SubspaceBase);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector2D(LinFloat64Vector2D vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(
            SubspaceBase,
            vgaProbePoint.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector3D(LinFloat64Vector3D vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(
            SubspaceBase,
            vgaProbePoint.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector4D(LinFloat64Vector4D vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(
            SubspaceBase,
            vgaProbePoint.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVectorNd(LinFloat64Vector vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(
            SubspaceBase,
            vgaProbePoint.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector HyperPlanePositionVector(RealVector vgaProbePoint)
    {
        return SubspaceDecoder.DecodeIpnsHyperPlaneCenter(SubspaceBase, vgaProbePoint);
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
            SubspaceDecoder.DecodeIpnsHyperPlaneCenter(SubspaceBase)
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
            SubspaceDecoder.DecodeIpnsHyperPlaneCenter(SubspaceBase, vgaProbePoint)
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
        return SubspaceDecoder.DecodeIpnsFlatCenter(SubspaceBase);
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
        return SubspaceDecoder.DecodeIpnsFlatCenter(SubspaceBase, vgaProbePoint);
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
            SubspaceDecoder.DecodeIpnsFlatCenter(SubspaceBase)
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
            SubspaceDecoder.DecodeIpnsFlatCenter(SubspaceBase, vgaProbePoint)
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