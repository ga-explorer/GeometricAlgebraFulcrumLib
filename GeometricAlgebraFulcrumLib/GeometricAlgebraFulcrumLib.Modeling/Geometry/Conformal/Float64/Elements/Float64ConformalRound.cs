using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

using RealVector = Vector<double>;

public class Float64ConformalRound :
    Float64ConformalElement
{
    public override Float64ConformalBlade Position { get; }

    public Float64ConformalBlade Center
        => Position;

    private double _radiusSquared;
    public override double RadiusSquared
    {
        get => _radiusSquared;
        set => _radiusSquared = value.IsValid() && !value.IsInfinite()
            ? value
            : throw new InvalidOperationException();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalRound(Float64ConformalSpace cgaGeometricSpace, CanonicalCGaBladeComponents components)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Round,
            components
        )
    {
        Position = cgaGeometricSpace.EncodeIpnsRound.Point(components.Center);

        _radiusSquared =
            Attitude.IsScalar ||
            Weight.IsNearZero() ||
            components.SquaredRadius.IsNearZero() ? 0d : components.SquaredRadius;

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalRound(Float64ConformalSpace cgaGeometricSpace, double weight, double radiusSquared, Float64ConformalBlade position, Float64ConformalBlade attitude)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Round,
            weight,
            attitude,
            attitude.VGaDual()
        )
    {
        Position = position;

        _radiusSquared =
            Attitude.IsScalar ||
            Weight.IsNearZero() ||
            radiusSquared.IsNearZero() ? 0d : radiusSquared;

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalRound(Float64ConformalSpace cgaGeometricSpace, double weight, double radiusSquared, Float64ConformalBlade position, Float64ConformalBlade attitude, Float64ConformalBlade attitudeNormal)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Round,
            weight,
            attitude,
            attitudeNormal
        )
    {
        Position = position;

        _radiusSquared =
            Attitude.IsScalar ||
            Weight.IsNearZero() ||
            radiusSquared.IsNearZero() ? 0d : radiusSquared;

        Debug.Assert(IsValid());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public sealed override bool IsValid()
    {
        return Weight.IsValid() &&
               Weight >= 0 &&
               Attitude.IsVGaBlade() &&
               Position.IsVGaVector() &&
               Attitude.Norm().IsNearOne() &&
               RadiusSquared.IsValid();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool IsSameElement(Float64ConformalElement element2, bool ignoreWeight = false)
    {
        if (element2 is not Float64ConformalRound round2)
            return false;

        if (!ignoreWeight && !Weight.IsNearEqual(element2.Weight))
            return false;

        if (!RadiusSquared.IsNearEqual(round2.RadiusSquared))
            return false;

        if (!Center.IsNearEqual(round2.Center))
            return false;

        if (!Attitude.IsNearEqual(round2.Attitude))
            return false;

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override CanonicalCGaBladeComponents ToEuclideanComponents()
    {
        return CanonicalCGaBladeComponents.RoundFromAttitude(
            Attitude.SpaceEncoder,
            AttitudeToEuclideanSubspace(),
            CenterToVector(),
            RadiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override Float64ConformalBlade EncodeAsOpnsBlade()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            ToEuclideanComponents().GetOpnsRoundBlade()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override Float64ConformalBlade EncodeAsIpnsBlade()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            ToEuclideanComponents().GetIpnsRoundBlade()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector CenterToVector()
    {
        return PositionToEuclideanVector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace CenterToXGaVector()
    {
        return PositionToEuclideanSubspace();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D CenterToVector2D()
    {
        return PositionToVector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D CenterToVector3D()
    {
        return PositionToVector3D();
    }


    public LinFloat64Vector2D RoundSurfacePointToVector2D(LinFloat64Vector2D egaProbeDirection, double distanceFromSurface)
    {
        if (IsPoint)
            return PositionToVector2D() +
                   egaProbeDirection.SetLength(distanceFromSurface);

        if (IsRoundPointPair)
            return PositionToVector2D() +
                   AttitudeToVector2D().SetLength(distanceFromSurface + RealRadius);

        if (IsRoundCircle)
            return PositionToVector2D() +
                   egaProbeDirection.SetLength(RealRadius + distanceFromSurface);

        return PositionToVector2D() +
               egaProbeDirection.SetLength(distanceFromSurface);
    }

    public LinFloat64Vector3D RoundSurfacePointToVector3D(LinFloat64Vector3D egaProbeDirection, double distanceFromSurface)
    {
        if (IsPoint)
            return PositionToVector3D() +
                   egaProbeDirection.SetLength(distanceFromSurface);

        if (IsRoundPointPair)
            return PositionToVector3D() +
                   AttitudeToVector3D().SetLength(RealRadius + distanceFromSurface);

        if (IsRoundCircle)
            return PositionToVector3D() +
                   egaProbeDirection.ProjectOnBivector(AttitudeToBivector3D()).SetLength(RealRadius + distanceFromSurface);

        if (IsRoundSphere)
            return PositionToVector3D() +
                   egaProbeDirection.SetLength(RealRadius + distanceFromSurface);

        return PositionToVector3D() +
               egaProbeDirection.SetLength(distanceFromSurface);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector2D> GetSurfacePointVectors2D()
    {
        var directionVectors =
            AttitudeToVectors2D().ToList();

        directionVectors.Add(
            -directionVectors.Aggregate(
                LinFloat64Vector2D.Zero,
                (a, b) => a + b
            ).VectorDivideByENorm()
        );

        return [
            ..directionVectors
                .Select(v => PositionToVector2D() + v * RealRadius)
        ];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector3D> GetSurfacePointVectors3D()
    {
        var directionVectors =
            AttitudeToVectors3D().ToList();

        directionVectors.Add(
            -directionVectors.Aggregate(
                LinFloat64Vector3D.Zero,
                (a, b) => a + b
            ).VectorDivideByENorm()
        );

        return [
            ..directionVectors
                .Select(v => PositionToVector3D() + v * RealRadius)
        ];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector> GetSurfacePointVectorsNd()
    {
        var directionVectors =
            AttitudeToVectorsNd().ToList();

        directionVectors.Add(
            -directionVectors.Aggregate(
                LinFloat64Vector.Zero,
                (a, b) => a + b
            ).DivideByENorm()
        );

        return [
            ..directionVectors
                .Select(v => PositionToVectorNd() + v * RealRadius)
        ];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<RealVector> GetSurfacePointVectors()
    {
        var directionVectors =
            AttitudeToVectors().ToList();

        directionVectors.Add(
            -directionVectors.Aggregate(
                RealVector.Build.Sparse(GeometricSpace.EuclideanSpaceBase.Dimensions),
                (a, b) => a + b
            ).Normalize(2)
        );

        return [
            ..directionVectors
                .Select(v => PositionToEuclideanVector() + v * RealRadius)
        ];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> GetSurfacePointVGaVectorBlades()
    {
        return [
            ..GetSurfacePointVectors()
                .Select(GeometricSpace.Encode.VGa.Vector)
        ];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> GetSurfacePointPGaVectorBlades()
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
    public bool SurfaceContainsVGaPoint2D(LinFloat64Vector2D egaPoint)
    {
        var v = egaPoint - PositionToVector2D();

        return IsDirectionParallelTo(v) &&
               v.L2NormSquared().IsNearEqual(RealRadiusSquared, GeometricSpace.Tolerances.Equivalence);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceContainsVGaPoint3D(LinFloat64Vector3D egaPoint)
    {
        var v = egaPoint - PositionToVector3D();

        return IsDirectionParallelTo(v) &&
               v.L2NormSquared().IsNearEqual(RealRadiusSquared, GeometricSpace.Tolerances.Equivalence);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceContainsVGaPoint(EuclideanSubspace egaPoint)
    {
        var v = egaPoint - PositionToEuclideanSubspace();

        return IsDirectionParallelTo(v) &&
               v.MagnitudeSquared().IsNearEqual(RealRadiusSquared, GeometricSpace.Tolerances.Equivalence);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsVGaPoint2D(LinFloat64Vector2D egaPoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        var v = egaPoint - PositionToVector2D();

        return IsDirectionNearParallelTo(v, tolerance) &&
               (v.L2Norm() - RealRadius).IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsVGaPoint3D(LinFloat64Vector3D egaPoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        var v = egaPoint - PositionToVector3D();

        return IsDirectionNearParallelTo(v, tolerance) &&
               (v.L2Norm() - RealRadius).IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SurfaceNearContainsVGaPoint(EuclideanSubspace egaPoint, double tolerance = Float64Utils.DefaultTolerance)
    {
        var v = egaPoint - PositionToEuclideanSubspace();

        return IsDirectionNearParallelTo(v, tolerance) &&
               (v.Magnitude() - RealRadius).IsNearZero(tolerance);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalRound TranslateBy(LinFloat64Vector2D egaVector)
    {
        return new Float64ConformalRound(
            GeometricSpace,
            Weight,
            RadiusSquared,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalRound TranslateBy(LinFloat64Vector3D egaVector)
    {
        return new Float64ConformalRound(
            GeometricSpace,
            Weight,
            RadiusSquared,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalRound TranslateBy(LinFloat64Vector egaVector)
    {
        return new Float64ConformalRound(
            GeometricSpace,
            Weight,
            RadiusSquared,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalRound TranslateBy(EuclideanSubspace egaVector)
    {
        return new Float64ConformalRound(
            GeometricSpace,
            Weight,
            RadiusSquared,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalRound TranslateBy(Float64ConformalBlade egaVector)
    {
        Debug.Assert(egaVector.IsVGaVector());

        return new Float64ConformalRound(
            GeometricSpace,
            Weight,
            RadiusSquared,
            Position + egaVector,
            Attitude,
            AttitudeNormal
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalRound ScaleBy(double scalingFactor)
    {
        return EncodeAsOpnsBlade().ScaleBy(scalingFactor).DecodeOpnsRound.Round();
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalRound RotateUsing(ILinFloat64Angle angle, LinFloat64Vector2D egaAxisPoint)
    {
        return EncodeAsOpnsBlade()
            .Rotate2DUsing(angle, egaAxisPoint)
            .DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalRound RotateUsing(ILinFloat64Angle angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return EncodeAsOpnsBlade()
            .Rotate3DUsing(angle, egaAxisPoint, egaAxisVector)
            .DecodeOpnsRound.Round();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        if (Weight.IsNearZero())
            return "Zero Conformal Round";

        return new StringBuilder()
            .AppendLine("Conformal Round:")
            .AppendLine($"   Weight: ${BasisSpecs.ToLaTeX(Weight)}$")
            .AppendLine($"   Unit Direction Grade: ${Attitude.Grade}$")
            .AppendLine($"   Unit Direction: ${Attitude.ToLaTeX()}$")
            .AppendLine($"   Unit Direction Normal: ${AttitudeNormal.ToLaTeX()}$")
            .AppendLine($"   Position: ${Position.ToLaTeX()}$")
            .AppendLine($"   Squared Radius: ${BasisSpecs.ToLaTeX(RadiusSquared)}$")
            .AppendLine($"   OPNS Blade: ${EncodeAsOpnsBlade().ToLaTeX()}$")
            .AppendLine($"   IPNS Blade: ${EncodeAsIpnsBlade().ToLaTeX()}$")
            .ToString();
    }
}