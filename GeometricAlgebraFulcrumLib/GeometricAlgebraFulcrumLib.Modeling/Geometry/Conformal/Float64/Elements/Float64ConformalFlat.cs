using System.Data;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

using RealVector = Vector<double>;

public class Float64ConformalFlat :
    Float64ConformalElement
{
    public override Float64ConformalBlade Position { get; }

    public override double RadiusSquared
    {
        get => 0d;
        set => throw new ReadOnlyException();
    }

    public double OriginToHyperPlaneDistance
    {
        get
        {
            Debug.Assert(Attitude.Grade == VSpaceDimensions - 3);

            return Position.Lcp(AttitudeNormal).ScalarSubspaceValue;
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalFlat(Float64ConformalSpace cgaGeometricSpace, CanonicalCGaBladeComponents components)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Round,
            components
        )
    {
        Position = cgaGeometricSpace.EncodeIpnsRound.Point(components.Center);

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalFlat(Float64ConformalSpace cgaGeometricSpace, double weight, Float64ConformalBlade position, Float64ConformalBlade attitude)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Flat,
            weight,
            attitude,
            attitude.VGaDual()
        )
    {
        Position = position;

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalFlat(Float64ConformalSpace cgaGeometricSpace, double weight, Float64ConformalBlade position, Float64ConformalBlade attitude, Float64ConformalBlade attitudeNormal)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Flat,
            weight,
            attitude,
            attitudeNormal
        )
    {
        Position = position;

        Debug.Assert(IsValid());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public sealed override bool IsValid()
    {
        return Weight >= 0 &&
               Attitude.IsVGaBlade() &&
               Position.IsVGaVector() &&
               Attitude.Norm().IsNearOne();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool IsSameElement(Float64ConformalElement element2, bool ignoreWeight = false)
    {
        if (element2 is not Float64ConformalFlat flat2)
            return false;

        if (!ignoreWeight && !Weight.IsNearEqual(element2.Weight))
            return false;

        if (!Attitude.IsNearEqual(flat2.Attitude))
            return false;

        if (!SurfaceNearContainsPoint(element2.Position))
            return false;

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override CanonicalCGaBladeComponents ToEuclideanComponents()
    {
        return CanonicalCGaBladeComponents.FlatFromAttitude(
            Attitude.SpaceEncoder,
            AttitudeToEuclideanSubspace(),
            PositionToEuclideanVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override Float64ConformalBlade EncodeAsOpnsBlade()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            ToEuclideanComponents().GetOpnsFlatBlade()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override Float64ConformalBlade EncodeAsIpnsBlade()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            ToEuclideanComponents().GetIpnsFlatBlade()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade EncodePGaBlade()
    {
        return EncodeAsIpnsBlade().IpnsToPGa();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector2D> GetSurfacePointVectors2D()
    {
        var pointList = new List<LinFloat64Vector2D>(Attitude.Grade + 1)
        {
            PositionToVector2D()
        };

        pointList.AddRange(
            AttitudeToVectors2D()
                .Select(v =>
                    PositionToVector2D() + v
                )
        );

        return pointList;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector3D> GetSurfacePointVectors3D()
    {
        var pointList = new List<LinFloat64Vector3D>(Attitude.Grade + 1)
        {
            PositionToVector3D()
        };

        pointList.AddRange(
            AttitudeToVectors3D()
                .Select(v =>
                    PositionToVector3D() + v
                )
        );

        return pointList;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<RealVector> GetSurfacePointVectors()
    {
        var pointList = new List<RealVector>(Attitude.Grade + 1)
        {
            PositionToEuclideanVector()
        };

        pointList.AddRange(
            AttitudeToVectors().Select(v => PositionToEuclideanVector() + v)
        );

        return pointList;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> GetSurfacePointVGaBlades()
    {
        return [
            ..GetSurfacePointVectors()
                .Select(GeometricSpace.Encode.VGa.Vector)
        ];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> GetSurfacePointPGaBlades()
    {
        return [
            ..GetSurfacePointVectors()
                .Select(GeometricSpace.Encode.PGa.Point)
        ];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> GetSurfacePointIpnsBlades()
    {
        return [
            ..GetSurfacePointVectors()
                .Select(GeometricSpace.Encode.IpnsRound.Point)
        ];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> GetSurfacePointOpnsFlatBlades()
    {
        return [
            ..GetSurfacePointVectors()
                .Select(GeometricSpace.Encode.OpnsFlat.Point)
        ];
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceContainsPoint(LinFloat64Vector2D egaPoint)
    {
        return IsDirectionParallelTo(egaPoint - PositionToVector2D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceContainsPoint(LinFloat64Vector3D egaPoint)
    {
        return IsDirectionParallelTo(egaPoint - PositionToVector3D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceContainsPoint(LinFloat64Vector egaPoint)
    {
        return IsDirectionParallelTo(egaPoint - PositionToVectorNd());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceContainsPoint(RealVector egaPoint)
    {
        return IsDirectionParallelTo(egaPoint - PositionToEuclideanSubspace());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsPoint(double egaPointX, double egaPointY, double tolerance = Float64Utils.DefaultTolerance)
    {
        var egaPoint = LinFloat64Vector2D.Create(egaPointX, egaPointY);

        return IsDirectionNearParallelTo(egaPoint - PositionToVector2D(), tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsPoint(LinFloat64Vector2D egaPoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsDirectionNearParallelTo(egaPoint - PositionToVector2D(), tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsPoint(double egaPointX, double egaPointY, double egaPointZ, double tolerance)
    {
        var egaPoint = LinFloat64Vector3D.Create(egaPointX, egaPointY, egaPointZ);

        return IsDirectionNearParallelTo(egaPoint - PositionToVector3D(), tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsPoint(LinFloat64Vector3D egaPoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsDirectionNearParallelTo(egaPoint - PositionToVector3D(), tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsPoint(LinFloat64Vector egaPoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsDirectionNearParallelTo(egaPoint - PositionToVectorNd(), tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsPoint(RealVector egaPoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsDirectionNearParallelTo(egaPoint - PositionToEuclideanSubspace(), tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsPoint(Float64ConformalBlade egaPoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        return IsDirectionNearParallelTo(
            (egaPoint - Position).DecodeVGaDirection.EuclideanSubspace(),
            tolerance
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalFlat TranslateBy(LinFloat64Vector2D egaVector)
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            Weight,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalFlat TranslateBy(LinFloat64Vector3D egaVector)
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            Weight,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalFlat TranslateBy(LinFloat64Vector egaVector)
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            Weight,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat TranslateBy(RealVector egaVector)
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            Weight,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalFlat TranslateBy(Float64ConformalBlade egaVector)
    {
        Debug.Assert(egaVector.IsVGaVector());

        return new Float64ConformalFlat(
            GeometricSpace,
            Weight,
            Position + egaVector,
            Attitude,
            AttitudeNormal
        );
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalFlat ScaleBy(double scalingFactor)
    {
        return EncodeAsOpnsBlade().ScaleBy(scalingFactor).DecodeOpnsFlat.Flat();
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalFlat RotateUsing(ILinFloat64Angle angle, LinFloat64Vector2D egaAxisPoint)
    {
        return EncodeAsOpnsBlade()
            .Rotate2DUsing(angle, egaAxisPoint)
            .DecodeOpnsFlat.Flat();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalFlat RotateUsing(ILinFloat64Angle angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return EncodeAsOpnsBlade()
            .Rotate3DUsing(angle, egaAxisPoint, egaAxisVector)
            .DecodeOpnsFlat.Flat();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        if (Weight.IsNearZero())
            return "Zero Conformal Flat";

        return new StringBuilder()
            .AppendLine("Conformal Flat:")
            .AppendLine($"   Weight: ${BasisSpecs.ToLaTeX(Weight)}$")
            .AppendLine($"   Unit Direction Grade: ${Attitude.Grade}$")
            .AppendLine($"   Unit Direction: ${Attitude.ToLaTeX()}$")
            .AppendLine($"   Unit Direction Normal: ${AttitudeNormal.ToLaTeX()}$")
            .AppendLine($"   Position: ${Position.ToLaTeX()}$")
            .AppendLine($"   OPNS Blade: ${EncodeAsOpnsBlade().ToLaTeX()}$")
            .AppendLine($"   IPNS Blade: ${EncodeAsIpnsBlade().ToLaTeX()}$")
            .AppendLine($"    PGA Blade: ${EncodePGaBlade().ToLaTeX()}$")
            .ToString();
    }
}