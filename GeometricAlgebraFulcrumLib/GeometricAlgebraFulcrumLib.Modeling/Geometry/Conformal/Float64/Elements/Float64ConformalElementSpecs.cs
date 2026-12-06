using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

public sealed class Float64ConformalElementSpecs :
    IEquatable<Float64ConformalElementSpecs>
{
    public static Float64ConformalElementSpecs PGaFlatPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.PGa,
            0
        );

    public static Float64ConformalElementSpecs PGaFlatLine2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.PGa,
            1
        );

    public static Float64ConformalElementSpecs PGaFlatPlane2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.PGa,
            2
        );


    public static Float64ConformalElementSpecs PGaFlatPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.PGa,
            0
        );

    public static Float64ConformalElementSpecs PGaFlatLine3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.PGa,
            1
        );

    public static Float64ConformalElementSpecs PGaFlatPlane3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.PGa,
            2
        );

    public static Float64ConformalElementSpecs PGaFlatVolume3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.PGa,
            3
        );


    public static Float64ConformalElementSpecs OpnsDirectionPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Opns,
            0
        );

    public static Float64ConformalElementSpecs OpnsDirectionLine2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Opns,
            1
        );

    public static Float64ConformalElementSpecs OpnsDirectionPlane2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Opns,
            2
        );


    public static Float64ConformalElementSpecs OpnsDirectionPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Opns,
            0
        );

    public static Float64ConformalElementSpecs OpnsDirectionLine3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Opns,
            1
        );

    public static Float64ConformalElementSpecs OpnsDirectionPlane3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Opns,
            2
        );

    public static Float64ConformalElementSpecs OpnsDirectionVolume3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Opns,
            3
        );


    public static Float64ConformalElementSpecs OpnsTangentPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Opns,
            0
        );

    public static Float64ConformalElementSpecs OpnsTangentLine2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Opns,
            1
        );

    public static Float64ConformalElementSpecs OpnsTangentPlane2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Opns,
            2
        );


    public static Float64ConformalElementSpecs OpnsTangentPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Opns,
            0
        );

    public static Float64ConformalElementSpecs OpnsTangentLine3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Opns,
            1
        );

    public static Float64ConformalElementSpecs OpnsTangentPlane3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Opns,
            2
        );

    public static Float64ConformalElementSpecs OpnsTangentVolume3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Opns,
            3
        );


    public static Float64ConformalElementSpecs OpnsFlatPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Opns,
            0
        );

    public static Float64ConformalElementSpecs OpnsFlatLine2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Opns,
            1
        );

    public static Float64ConformalElementSpecs OpnsFlatPlane2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Opns,
            2
        );


    public static Float64ConformalElementSpecs OpnsFlatPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Opns,
            0
        );

    public static Float64ConformalElementSpecs OpnsFlatLine3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Opns,
            1
        );

    public static Float64ConformalElementSpecs OpnsFlatPlane3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Opns,
            2
        );

    public static Float64ConformalElementSpecs OpnsFlatVolume3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Opns,
            3
        );


    public static Float64ConformalElementSpecs OpnsRoundPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Opns,
            0
        );

    public static Float64ConformalElementSpecs OpnsRoundPointPair2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Opns,
            1
        );

    public static Float64ConformalElementSpecs OpnsRoundCircle2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Opns,
            2
        );


    public static Float64ConformalElementSpecs OpnsRoundPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Opns,
            0
        );

    public static Float64ConformalElementSpecs OpnsRoundPointPair3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Opns,
            1
        );

    public static Float64ConformalElementSpecs OpnsRoundCircle3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Opns,
            2
        );

    public static Float64ConformalElementSpecs OpnsRoundSphere3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Opns,
            3
        );


    public static Float64ConformalElementSpecs IpnsDirectionPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Ipns,
            0
        );

    public static Float64ConformalElementSpecs IpnsDirectionLine2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Ipns,
            1
        );

    public static Float64ConformalElementSpecs IpnsDirectionPlane2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Ipns,
            2
        );


    public static Float64ConformalElementSpecs IpnsDirectionPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Ipns,
            0
        );

    public static Float64ConformalElementSpecs IpnsDirectionLine3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Ipns,
            1
        );

    public static Float64ConformalElementSpecs IpnsDirectionPlane3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Ipns,
            2
        );

    public static Float64ConformalElementSpecs IpnsDirectionVolume3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Direction,
            CGaBladeEncoding.Ipns,
            3
        );


    public static Float64ConformalElementSpecs IpnsTangentPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Ipns,
            0
        );

    public static Float64ConformalElementSpecs IpnsTangentLine2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Ipns,
            1
        );

    public static Float64ConformalElementSpecs IpnsTangentPlane2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Ipns,
            2
        );


    public static Float64ConformalElementSpecs IpnsTangentPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Ipns,
            0
        );

    public static Float64ConformalElementSpecs IpnsTangentLine3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Ipns,
            1
        );

    public static Float64ConformalElementSpecs IpnsTangentPlane3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Ipns,
            2
        );

    public static Float64ConformalElementSpecs IpnsTangentVolume3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.Ipns,
            3
        );


    public static Float64ConformalElementSpecs IpnsFlatPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            0
        );

    public static Float64ConformalElementSpecs IpnsFlatLine2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            1
        );

    public static Float64ConformalElementSpecs IpnsFlatPlane2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            2
        );


    public static Float64ConformalElementSpecs IpnsFlatPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            0
        );

    public static Float64ConformalElementSpecs IpnsFlatLine3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            1
        );

    public static Float64ConformalElementSpecs IpnsFlatPlane3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            2
        );

    public static Float64ConformalElementSpecs IpnsFlatVolume3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Flat,
            CGaBladeEncoding.Ipns,
            3
        );


    public static Float64ConformalElementSpecs IpnsRoundPoint2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Ipns,
            0
        );

    public static Float64ConformalElementSpecs IpnsRoundPointPair2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Ipns,
            1
        );

    public static Float64ConformalElementSpecs IpnsRoundCircle2D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space4D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Ipns,
            2
        );


    public static Float64ConformalElementSpecs IpnsRoundPoint3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Ipns,
            0
        );

    public static Float64ConformalElementSpecs IpnsRoundPointPair3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Ipns,
            1
        );

    public static Float64ConformalElementSpecs IpnsRoundCircle3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Ipns,
            2
        );

    public static Float64ConformalElementSpecs IpnsRoundSphere3D { get; }
        = new Float64ConformalElementSpecs(
            Float64ConformalSpace.Space5D,
            CGaBladeKind.Round,
            CGaBladeEncoding.Ipns,
            3
        );

    public static Float64ConformalElementSpecs VGaDirection(Float64ConformalSpace cgaGeometricSpace, int grade)
    {
        return new Float64ConformalElementSpecs(
            cgaGeometricSpace,
            CGaBladeKind.Direction,
            CGaBladeEncoding.VGa,
            grade
        );
    }

    public static Float64ConformalElementSpecs VGaTangent(Float64ConformalSpace cgaGeometricSpace, int grade)
    {
        return new Float64ConformalElementSpecs(
            cgaGeometricSpace,
            CGaBladeKind.Tangent,
            CGaBladeEncoding.VGa,
            grade
        );
    }

    public static Float64ConformalElementSpecs VGaFlat(Float64ConformalSpace cgaGeometricSpace, int grade)
    {
        return new Float64ConformalElementSpecs(
            cgaGeometricSpace,
            CGaBladeKind.Flat,
            CGaBladeEncoding.VGa,
            grade
        );
    }

    public static Float64ConformalElementSpecs VGaRound(Float64ConformalSpace cgaGeometricSpace, int grade)
    {
        return new Float64ConformalElementSpecs(
            cgaGeometricSpace,
            CGaBladeKind.Round,
            CGaBladeEncoding.VGa,
            grade
        );
    }


    public Float64ConformalSpace GeometricSpace { get; }

    public QuadraticSpaceBasisSpecs BasisSpecs
        => GeometricSpace.BasisSpecs;

    public CGaBladeKind Kind { get; }

    public CGaBladeEncoding Encoding { get; }

    public int VGaDirectionGrade { get; }

    public bool IsDirection
        => Kind == CGaBladeKind.Direction;

    public bool IsOpnsDirection
        => Kind == CGaBladeKind.Direction &&
           Encoding == CGaBladeEncoding.Opns;

    public bool IsIpnsDirection
        => Kind == CGaBladeKind.Direction &&
           Encoding == CGaBladeEncoding.Ipns;

    public bool IsTangent
        => Kind == CGaBladeKind.Tangent;

    public bool IsOpnsTangent
        => Kind == CGaBladeKind.Tangent &&
           Encoding == CGaBladeEncoding.Opns;

    public bool IsIpnsTangent
        => Kind == CGaBladeKind.Tangent &&
           Encoding == CGaBladeEncoding.Ipns;

    public bool IsFlat
        => Kind == CGaBladeKind.Flat;

    public bool IsPGaFlat
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.PGa;

    public bool IsPGaFlatPoint
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.PGa &&
           VGaDirectionGrade == 0;

    public bool IsPGaFlatLine
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.PGa &&
           VGaDirectionGrade == 1;

    public bool IsPGaFlatPlane
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.PGa &&
           VGaDirectionGrade == 2;

    public bool IsOpnsFlat
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.Opns;

    public bool IsOpnsFlatPoint
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.Opns &&
           VGaDirectionGrade == 0;

    public bool IsOpnsFlatLine
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.Opns &&
           VGaDirectionGrade == 1;

    public bool IsOpnsFlatPlane
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.Opns &&
           VGaDirectionGrade == 2;

    public bool IsIpnsFlat
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.Ipns;

    public bool IsIpnsFlatPoint
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.Ipns &&
           VGaDirectionGrade == 0;

    public bool IsIpnsFlatLine
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.Ipns &&
           VGaDirectionGrade == 1;

    public bool IsIpnsFlatPlane
        => Kind == CGaBladeKind.Flat &&
           Encoding == CGaBladeEncoding.Ipns &&
           VGaDirectionGrade == 2;

    public bool IsRound
        => Kind == CGaBladeKind.Round;

    public bool IsOpnsRound
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Opns;

    public bool IsIpnsRound
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Ipns;

    public bool IsOpnsRoundPoint
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Opns &&
           VGaDirectionGrade == 0;

    public bool IsOpnsRoundPointPair
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Opns &&
           VGaDirectionGrade == 1;

    public bool IsOpnsRoundCircle
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Opns &&
           VGaDirectionGrade == 2;

    public bool IsOpnsRoundSphere
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Opns &&
           VGaDirectionGrade == 3;

    public bool IsIpnsRoundPoint
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Ipns &&
           VGaDirectionGrade == 0;

    public bool IsIpnsRoundPointPair
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Ipns &&
           VGaDirectionGrade == 1;

    public bool IsIpnsRoundCircle
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Ipns &&
           VGaDirectionGrade == 2;

    public bool IsIpnsRoundSphere
        => Kind == CGaBladeKind.Round &&
           Encoding == CGaBladeEncoding.Ipns &&
           VGaDirectionGrade == 3;

    public bool IsVGa
        => Encoding == CGaBladeEncoding.VGa;

    public bool IsHGa
        => Encoding == CGaBladeEncoding.HGa;

    public bool IsPGa
        => Encoding == CGaBladeEncoding.PGa;

    public bool IsOpns
        => Encoding == CGaBladeEncoding.Opns;

    public bool IsIpns
        => Encoding == CGaBladeEncoding.Ipns;

    public bool VGaIs2D
        => GeometricSpace.Is4D;

    public bool VGaIs3D
        => GeometricSpace.Is5D;

    public bool VGaDirectionIsUndefined
        => VGaDirectionGrade < 0;

    public bool VGaDirectionIsScalar
        => VGaDirectionGrade == 0;

    public bool VGaDirectionIsVector
        => VGaDirectionGrade == 1;

    public bool VGaDirectionIsBivector
        => VGaDirectionGrade == 2;

    public bool VGaDirectionIsTrivector
        => VGaDirectionGrade == 4;

    public bool VGaDirectionIsPseudoVector
        => VGaDirectionGrade == GeometricSpace.VSpaceDimensions - 3;

    public bool VGaDirectionIsPseudoScalar
        => VGaDirectionGrade == GeometricSpace.VSpaceDimensions - 2;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalElementSpecs(Float64ConformalSpace cgaGeometricSpace, CGaBladeKind kind, CGaBladeEncoding encoding)
    {
        GeometricSpace = cgaGeometricSpace;
        Kind = kind;
        Encoding = encoding;
        VGaDirectionGrade = -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalElementSpecs(Float64ConformalSpace cgaGeometricSpace, CGaBladeKind kind, CGaBladeEncoding encoding, int egaDirectionGrade)
    {
        GeometricSpace = cgaGeometricSpace;
        Kind = kind;
        Encoding = encoding;
        VGaDirectionGrade = egaDirectionGrade;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement CreateParametricElement(Float64ScalarRange timeRange, Func<double, Float64ConformalElement> getBladeFunc)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            timeRange,
            getBladeFunc
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement CreateParametricElement(Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            timeRange,
            t => getBladeFunc(t).Decode.Element(this)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement CreateParametricElement(Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, ILinFloat64Vector2D vgaProbePoint)
    {
        var egaProbePointBlade =
            vgaProbePoint.EncodeVGaVector(GeometricSpace);

        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointBlade,
                    this
                )
            );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement CreateParametricElement(Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, ILinFloat64Vector3D vgaProbePoint)
    {
        var egaProbePointBlade =
            vgaProbePoint.EncodeVGaVector(GeometricSpace);

        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointBlade,
                    this
                )
            );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement CreateParametricElement(Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, LinFloat64Vector vgaProbePoint)
    {
        var egaProbePointBlade =
            vgaProbePoint.EncodeVGaVector(GeometricSpace);

        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointBlade,
                    this
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement CreateParametricElement(Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, RealVector vgaProbePoint)
    {
        var egaProbePointBlade =
            vgaProbePoint.EncodeVGaVector(GeometricSpace);

        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointBlade,
                    this
                )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement CreateParametricElement(Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, Float64Path2D egaProbePointCurve)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointCurve
                        .GetValue(t)
                        .EncodeVGaVector(GeometricSpace),
                    this
                )
            );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement CreateParametricElement(Float64ScalarRange timeRange, Func<double, Float64ConformalBlade> getBladeFunc, Float64Path3D egaProbePointCurve)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            timeRange,
            t =>
                getBladeFunc(t).Decode.Element(
                    egaProbePointCurve
                        .GetValue(t)
                        .EncodeVGaVector(GeometricSpace),
                    this
                )
            );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Float64ConformalElementSpecs? other)
    {
        if (ReferenceEquals(null, other)) return false;
        if (ReferenceEquals(this, other)) return true;
        return Kind == other.Kind && Encoding == other.Encoding && VGaDirectionGrade == other.VGaDirectionGrade;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode()
    {
        return HashCode.Combine((int)Kind, (int)Encoding, VGaDirectionGrade);
    }
}