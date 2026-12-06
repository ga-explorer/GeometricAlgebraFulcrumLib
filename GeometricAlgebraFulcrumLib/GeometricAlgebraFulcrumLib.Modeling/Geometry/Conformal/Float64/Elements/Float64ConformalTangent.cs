using System.Data;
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

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

public class Float64ConformalTangent :
    Float64ConformalElement
{
    public override Float64ConformalBlade Position { get; }

    public override double RadiusSquared
    {
        get => 0d;
        set => throw new ReadOnlyException();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalTangent(Float64ConformalSpace cgaGeometricSpace, CanonicalCGaBladeComponents components)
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
    internal Float64ConformalTangent(Float64ConformalSpace cgaGeometricSpace, double weight, Float64ConformalBlade position, Float64ConformalBlade attitude)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Tangent,
            weight,
            attitude,
            attitude.VGaDual()
        )
    {
        Position = position;

        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalTangent(Float64ConformalSpace cgaGeometricSpace, double weight, Float64ConformalBlade position, Float64ConformalBlade attitude, Float64ConformalBlade attitudeNormal)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Tangent,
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
        return Weight.IsValid() &&
               Weight >= 0 &&
               Attitude.IsVGaBlade() &&
               Position.IsVGaVector() &&
               Attitude.Norm().IsNearOne();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool IsSameElement(Float64ConformalElement element2, bool ignoreWeight = false)
    {
        if (element2 is not Float64ConformalTangent tangent2)
            return false;

        if (!ignoreWeight && !Weight.IsNearEqual(element2.Weight))
            return false;

        if (!Position.IsNearEqual(tangent2.Position))
            return false;

        if (!Attitude.IsNearEqual(tangent2.Attitude))
            return false;

        return true;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override CanonicalCGaBladeComponents ToEuclideanComponents()
    {
        return CanonicalCGaBladeComponents.TangentFromAttitude(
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
            ToEuclideanComponents().GetOpnsTangentBlade()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override Float64ConformalBlade EncodeAsIpnsBlade()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            ToEuclideanComponents().GetIpnsTangentBlade()
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalTangent TranslateBy(LinFloat64Vector2D egaVector)
    {
        return new Float64ConformalTangent(
            GeometricSpace,
            Weight,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalTangent TranslateBy(LinFloat64Vector3D egaVector)
    {
        return new Float64ConformalTangent(
            GeometricSpace,
            Weight,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalTangent TranslateBy(LinFloat64Vector egaVector)
    {
        return new Float64ConformalTangent(
            GeometricSpace,
            Weight,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalTangent TranslateBy(EuclideanSubspace egaVector)
    {
        return new Float64ConformalTangent(
            GeometricSpace,
            Weight,
            Position + egaVector.EncodeVGaVector(GeometricSpace),
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalTangent TranslateBy(Float64ConformalBlade egaVector)
    {
        Debug.Assert(egaVector.IsVGaVector());

        return new Float64ConformalTangent(
            GeometricSpace,
            Weight,
            Position + egaVector,
            Attitude,
            AttitudeNormal
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalTangent ScaleBy(double scalingFactor)
    {
        return EncodeAsOpnsBlade().ScaleBy(scalingFactor).DecodeOpnsTangent.Tangent();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalTangent RotateUsing(ILinFloat64Angle angle, LinFloat64Vector2D egaAxisPoint)
    {
        return EncodeAsOpnsBlade()
            .Rotate2DUsing(angle, egaAxisPoint)
            .DecodeOpnsTangent.Tangent();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalTangent RotateUsing(ILinFloat64Angle angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return EncodeAsOpnsBlade()
            .Rotate3DUsing(angle, egaAxisPoint, egaAxisVector)
            .DecodeOpnsTangent.Tangent();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        if (Weight.IsNearZero())
            return "Zero Conformal Tangent";

        return new StringBuilder()
            .AppendLine("Conformal Tangent:")
            .AppendLine($"   Weight: ${BasisSpecs.ToLaTeX(Weight)}$")
            .AppendLine($"   Unit Direction Grade: ${Attitude.Grade}$")
            .AppendLine($"   Unit Direction: ${Attitude.ToLaTeX()}$")
            .AppendLine($"   Unit Direction Normal: ${AttitudeNormal.ToLaTeX()}$")
            .AppendLine($"   Position: ${Position.DecodeVGaDirection.Vector3D()}$")
            .AppendLine($"   OPNS Blade: ${EncodeAsOpnsBlade().ToLaTeX()}$")
            .AppendLine($"   IPNS Blade: ${EncodeAsIpnsBlade().ToLaTeX()}$")
            .ToString();
    }
}