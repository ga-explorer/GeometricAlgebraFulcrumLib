using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using System.Data;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

public class Float64ConformalDirection :
    Float64ConformalElement
{
    public override Float64ConformalBlade Position
        => GeometricSpace.ZeroVectorBlade;

    public override double RadiusSquared
    {
        get => 0d;
        set => throw new ReadOnlyException();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalDirection(Float64ConformalSpace cgaGeometricSpace, CanonicalCGaBladeComponents components)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Round,
            components
        )
    {
        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalDirection(Float64ConformalSpace cgaGeometricSpace, double weight, Float64ConformalBlade attitude)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Direction,
            weight,
            attitude,
            attitude.VGaDual()
        )
    {
        Debug.Assert(IsValid());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalDirection(Float64ConformalSpace cgaGeometricSpace, double weight, Float64ConformalBlade attitude, Float64ConformalBlade attitudeNormal)
        : base(
            cgaGeometricSpace,
            CGaBladeKind.Direction,
            weight,
            attitude,
            attitudeNormal
        )
    {
        Debug.Assert(IsValid());
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public sealed override bool IsValid()
    {
        return Weight.IsValid() &&
               Weight >= 0 &&
               Attitude.IsVGaBlade() &&
               Attitude.Norm().IsNearOne() &&
               Position.IsZero();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override bool IsSameElement(Float64ConformalElement element2, bool ignoreWeight = false)
    {
        if (element2 is not Float64ConformalDirection direction2)
            return false;

        if (!ignoreWeight && !Weight.IsNearEqual(element2.Weight))
            return false;

        if (!Attitude.IsNearEqual(direction2.Attitude))
            return false;

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override CanonicalCGaBladeComponents ToEuclideanComponents()
    {
        return CanonicalCGaBladeComponents.DirectionFromAttitude(
            Attitude.SpaceEncoder,
            AttitudeToEuclideanSubspace()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override Float64ConformalBlade EncodeAsOpnsBlade()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            ToEuclideanComponents().GetOpnsDirectionBlade()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override Float64ConformalBlade EncodeAsIpnsBlade()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            ToEuclideanComponents().GetIpnsDirectionBlade()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalDirection ScaleBy(double scalingFactor)
    {
        return new Float64ConformalDirection(
            GeometricSpace,
            Weight * scalingFactor,
            Attitude,
            AttitudeNormal
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalDirection RotateUsing(ILinFloat64Angle angle, LinFloat64Vector2D egaAxisPoint)
    {
        return EncodeAsOpnsBlade()
            .Rotate2DUsing(angle, egaAxisPoint)
            .DecodeOpnsDirection.Direction();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public new Float64ConformalDirection RotateUsing(ILinFloat64Angle angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return EncodeAsOpnsBlade()
            .Rotate3DUsing(angle, egaAxisPoint, egaAxisVector)
            .DecodeOpnsDirection.Direction();
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override string ToString()
    {
        if (Weight.IsNearZero())
            return "Zero Conformal Direction";

        return new StringBuilder()
            .AppendLine("Conformal Direction:")
            .AppendLine($"   Weight: ${BasisSpecs.ToLaTeX(Weight)}$")
            .AppendLine($"   Unit Direction Grade: ${Attitude.Grade}$")
            .AppendLine($"   Unit Direction: ${Attitude.ToLaTeX()}$")
            .AppendLine($"   Unit Direction Normal: ${AttitudeNormal.ToLaTeX()}$")
            .AppendLine($"   OPNS Blade: ${EncodeAsOpnsBlade().ToLaTeX()}$")
            .AppendLine($"   IPNS Blade: ${EncodeAsIpnsBlade().ToLaTeX()}$")
            .ToString();
    }
}