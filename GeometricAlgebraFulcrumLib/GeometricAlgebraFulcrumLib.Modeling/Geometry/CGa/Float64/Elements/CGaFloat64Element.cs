using GeometricAlgebraFulcrumLib.Algebra;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64.Angles;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Basic;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64.Basic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.LinearMaps.Outermorphisms;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Versors;


// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Elements;

public abstract class CGaFloat64Element :
    IAlgebraicElement
{
    public CGaFloat64ElementSpecs Specs { get; }

    public double Weight
    {
        get;
        set => field = value.IsValid() && value >= 0
            ? value
            : throw new InvalidOperationException();
    } = 1d;

    public abstract CGaFloat64Blade Position { get; }

    public CGaFloat64Blade Direction { get; }

    /// <summary>
    /// The normal direction is the unit orthogonal subspace to the direction of
    /// this element such that their product is the Euclidean pseudo-scalar Ie
    /// (i.e. they form a right-handed coordinate system; a positive determinant)
    /// </summary>
    public CGaFloat64Blade NormalDirection
        => Direction.VGaNormal();

    public abstract double RadiusSquared { get; set; }

    public double RealRadius
        => RadiusSquared.SqrtOfAbs();

    public double RealRadiusSquared
        => RadiusSquared.Abs();


    public CGaFloat64GeometricSpace GeometricSpace
        => Specs.GeometricSpace;

    public GaFloat64GeometricSpaceBasisSpecs BasisSpecs
        => Specs.GeometricSpace.BasisSpecs;

    public CGaFloat64Visualizer Visualizer
        => GeometricSpace switch
        {
            CGaFloat64GeometricSpace4D space => space.Visualizer,
            CGaFloat64GeometricSpace5D space => space.Visualizer,
            _ => throw new InvalidOperationException()
        };

    public int VSpaceDimensions
        => GeometricSpace.VSpaceDimensions;

    public CGaFloat64ElementKind Kind
        => Specs.Kind;

    public CGaFloat64ElementEncoding Encoding
        => Specs.Encoding;


    public bool IsDirection
        => Specs.IsDirection;

    public bool IsTangent
        => Specs.IsTangent;

    public bool IsFlat
        => Specs.IsFlat;

    public bool IsRound
        => Specs.IsRound;

    public bool IsPoint
        => Direction.Grade == 0;

    public bool IsLine
        => !IsRound && Direction.Grade == 1;

    public bool IsPlane
        => !IsRound && Direction.Grade == 2;

    public bool IsVolume
        => !IsRound && Direction.Grade == 3;

    public bool IsDirectionPoint
        => IsDirection && Direction.Grade == 0;

    public bool IsDirectionLine
        => IsDirection && Direction.Grade == 1;

    public bool IsDirectionPlane
        => IsDirection && Direction.Grade == 2;

    public bool IsDirectionVolume
        => IsDirection && Direction.Grade == 3;

    public bool IsDirectionHyperPlane
        => IsDirection && Direction.Grade == VSpaceDimensions - 2;

    public bool IsTangentPoint
        => IsTangent && Direction.Grade == 0;

    public bool IsTangentLine
        => IsTangent && Direction.Grade == 1;

    public bool IsTangentPlane
        => IsTangent && Direction.Grade == 2;

    public bool IsTangentVolume
        => IsTangent && Direction.Grade == 3;

    public bool IsTangentHyperPlane
        => IsTangent && Direction.Grade == VSpaceDimensions - 2;

    public bool IsFlatPoint
        => IsFlat && Direction.Grade == 0;

    public bool IsFlatLine
        => IsFlat && Direction.Grade == 1;

    public bool IsFlatPlane
        => IsFlat && Direction.Grade == 2;

    public bool IsFlatVolume
        => IsFlat && Direction.Grade == 3;

    public bool IsFlatHyperPlane
        => IsFlat && Direction.Grade == VSpaceDimensions - 2;

    public bool IsRoundPoint
        => IsRound && Direction.Grade == 0;

    public bool IsRoundPointPair
        => IsRound && Direction.Grade == 1;

    public bool IsRoundCircle
        => IsRound && Direction.Grade == 2;

    public bool IsRoundSphere
        => IsRound && Direction.Grade == 3;

    public bool IsRoundHyperSphere
        => IsRound && Direction.Grade == VSpaceDimensions - 2;

    public bool IsRealRoundPointPair
        => IsRound && Direction.Grade == 1 && RadiusSquared > 0;

    public bool IsRealRoundCircle
        => IsRound && Direction.Grade == 2 && RadiusSquared > 0;

    public bool IsRealRoundSphere
        => IsRound && Direction.Grade == 3 && RadiusSquared > 0;

    public bool IsRealRoundHyperSphere
        => IsRound && Direction.Grade == VSpaceDimensions - 2 && RadiusSquared > 0;

    public bool IsImaginaryRoundPointPair
        => IsRound && Direction.Grade == 1 && RadiusSquared < 0;

    public bool IsImaginaryRoundCircle
        => IsRound && Direction.Grade == 2 && RadiusSquared < 0;

    public bool IsImaginaryRoundSphere
        => IsRound && Direction.Grade == 3 && RadiusSquared < 0;

    public bool IsImaginaryRoundHyperSphere
        => IsRound && Direction.Grade == VSpaceDimensions - 2 && RadiusSquared < 0;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected CGaFloat64Element(CGaFloat64GeometricSpace cgaGeometricSpace, CGaFloat64ElementKind kind, double weight, CGaFloat64Blade direction)
    {
        Debug.Assert(
            direction.IsVGaBlade()
        );

        var directionNorm = direction.Norm();
        if (weight.IsValid() && !weight.IsNearZero() && !directionNorm.IsNearZero())
        {
            Weight = weight;
            Direction = direction.Divide(directionNorm);
        }
        else
        {
            Weight = 0d;
            Direction = cgaGeometricSpace.OneScalarBlade;
        }

        Specs = new CGaFloat64ElementSpecs(
            cgaGeometricSpace,
            kind,
            CGaFloat64ElementEncoding.VGa,
            Direction.Grade
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public abstract bool IsValid();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirection0D()
    {
        return Direction.Grade == 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirection1D()
    {
        return Direction.Grade == 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirection2D()
    {
        return Direction.Grade == 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirection3D()
    {
        return Direction.Grade == 3;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirection4D()
    {
        return Direction.Grade == 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOfGrade(int grade)
    {
        return Direction.Grade == grade;
    }


    public abstract bool IsSameElement(CGaFloat64Element element2, bool ignoreWeight = false);

    public abstract CGaFloat64Blade EncodeOpnsBlade();

    public abstract CGaFloat64Blade EncodeIpnsBlade();


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PositionToHGaPoint()
    {
        return Position.VGaVectorToHGaPoint();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PositionToPGaPoint()
    {
        return Position.VGaVectorToPGaPoint();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PositionToOpnsFlatPoint()
    {
        return Position.VGaVectorToOpnsFlatPoint();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PositionToIpnsPoint()
    {
        return Position.VGaVectorToIpnsPoint();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D PositionToVector2D()
    {
        return Position.Decode.VGaDirection.Vector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D PositionToVector3D()
    {
        return Position.Decode.VGaDirection.Vector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector PositionToVector()
    {
        return Position.Decode.VGaDirection.Vector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Vector PositionToXGaVector()
    {
        return Position.Decode.VGaDirection.XGaVector();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[] PositionToVectorArray1D()
    {
        return Position.Decode.VGaDirection.Vector().ToScalarArray(VSpaceDimensions - 2);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D DirectionToVector2D()
    {
        return Direction.Decode.VGaDirection.Vector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D DirectionToVector2D(double length)
    {
        return Direction.Decode.VGaDirection.Vector2D().SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D DirectionToVector3D()
    {
        return Direction.Decode.VGaDirection.Vector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D DirectionToVector3D(double length)
    {
        return Direction.Decode.VGaDirection.Vector3D().SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector DirectionToVector()
    {
        return Direction.Decode.VGaDirection.Vector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Vector DirectionToXGaVector()
    {
        return Direction.Decode.VGaDirection.XGaVector();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[] DirectionToVectorArray1D()
    {
        return Direction.Decode.VGaDirection.Vector().ToScalarArray(VSpaceDimensions - 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector2D DirectionToBivector2D()
    {
        return Direction.Decode.VGaDirection.Bivector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector3D DirectionToBivector3D()
    {
        return Direction.Decode.VGaDirection.Bivector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Bivector DirectionToXGaBivector()
    {
        return Direction.Decode.VGaDirection.Bivector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3D DirectionToTrivector3D()
    {
        return Direction.Decode.VGaDirection.Trivector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64KVector DirectionToXGaKVector()
    {
        return Direction.Decode.VGaDirection.KVector();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector2D> DirectionToVectors2D()
    {
        return Direction.Decode.VGaDirection.BladeToVectors2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector3D> DirectionToVectors3D()
    {
        return Direction.Decode.VGaDirection.BladeToVectors3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector> DirectionToVectors()
    {
        return Direction.Decode.VGaDirection.BladeToVectorsND();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<XGaFloat64Vector> DirectionToXGaVectors()
    {
        return Direction.Decode.VGaDirection.BladeToVectors();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] DirectionToColumnsArray2D()
    {
        return Direction.Decode.VGaDirection.BladeToVectors().ToColumnsArray2D(VSpaceDimensions - 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<CGaFloat64Blade> DirectionToVGaVectorBlades()
    {
        return Direction.Decode.VGaDirection.BladeToVectorVGaBlades();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D NormalDirectionToVector2D()
    {
        GeometricSpace.ValidateIs4D();

        return NormalDirection.Decode.VGaDirection.Vector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D NormalDirectionToVector2D(double length)
    {
        GeometricSpace.ValidateIs4D();

        return NormalDirection.Decode.VGaDirection.Vector2D().SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D NormalDirectionToVector3D()
    {
        return NormalDirection.Decode.VGaDirection.Vector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D NormalDirectionToVector3D(double length)
    {
        return NormalDirection.Decode.VGaDirection.Vector3D().SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector NormalDirectionToVector()
    {
        return NormalDirection.Decode.VGaDirection.Vector();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[] NormalDirectionToVectorArray1D()
    {
        return NormalDirection.Decode.VGaDirection.Vector().ToScalarArray(VSpaceDimensions - 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Vector NormalDirectionToXGaVector()
    {
        return NormalDirection.Decode.VGaDirection.XGaVector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector2D NormalDirectionToBivector2D()
    {
        return NormalDirection.Decode.VGaDirection.Bivector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector3D NormalDirectionToBivector3D()
    {
        return NormalDirection.Decode.VGaDirection.Bivector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64Bivector NormalDirectionToXGaBivector()
    {
        return NormalDirection.Decode.VGaDirection.Bivector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3D NormalDirectionToTrivector3D()
    {
        return NormalDirection.Decode.VGaDirection.Trivector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public XGaFloat64KVector NormalDirectionToXGaKVector()
    {
        return NormalDirection.Decode.VGaDirection.KVector();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector2D> NormalDirectionToVectors2D()
    {
        return NormalDirection.Decode.VGaDirection.BladeToVectors2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector3D> NormalDirectionToVectors3D()
    {
        return NormalDirection.Decode.VGaDirection.BladeToVectors3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector> NormalDirectionToVectors()
    {
        return NormalDirection.Decode.VGaDirection.BladeToVectorsND();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<XGaFloat64Vector> NormalDirectionToXGaVectors()
    {
        return NormalDirection.Decode.VGaDirection.BladeToVectors();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] NormalDirectionToColumnsArray2D()
    {
        return NormalDirection.Decode.VGaDirection.BladeToVectors().ToColumnsArray2D(VSpaceDimensions - 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<CGaFloat64Blade> NormalDirectionToVGaVectorBlades()
    {
        return NormalDirection.Decode.VGaDirection.BladeToVectorVGaBlades();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionParallelTo(LinFloat64Vector2D egaVector)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Op(Direction.InternalKVector)
            .IsZero;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionParallelTo(LinFloat64Vector3D egaVector)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Op(Direction.InternalKVector)
            .IsZero;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionParallelTo(LinFloat64Vector egaVector)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Op(Direction.InternalKVector)
            .IsZero;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionParallelTo(XGaFloat64Vector egaVector)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Op(Direction.InternalKVector)
            .IsZero;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOrthogonalTo(LinFloat64Vector2D egaVector)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Lcp(Direction.InternalKVector)
            .IsZero;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOrthogonalTo(LinFloat64Vector3D egaVector)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Lcp(Direction.InternalKVector)
            .IsZero;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOrthogonalTo(LinFloat64Vector egaVector)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Lcp(Direction.InternalKVector)
            .IsZero;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOrthogonalTo(XGaFloat64Vector egaVector)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Lcp(Direction.InternalKVector)
            .IsZero;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearParallelTo(LinFloat64Vector2D egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Op(Direction.InternalKVector)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearParallelTo(LinFloat64Vector3D egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Op(Direction.InternalKVector)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearParallelTo(LinFloat64Vector egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Op(Direction.InternalKVector)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearParallelTo(XGaFloat64Vector egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Op(Direction.InternalKVector)
            .IsNearZero(tolerance);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearOrthogonalTo(LinFloat64Vector2D egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Lcp(Direction.InternalKVector)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearOrthogonalTo(LinFloat64Vector3D egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Lcp(Direction.InternalKVector)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearOrthogonalTo(LinFloat64Vector egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Lcp(Direction.InternalKVector)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearOrthogonalTo(XGaFloat64Vector egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.XGaVector(egaVector)
            .Lcp(Direction.InternalKVector)
            .IsNearZero(tolerance);
    }


    public LinFloat64Vector2D SurfacePointToVector2D(LinFloat64Vector2D egaProbeDirection, double distanceFromPosition, double distanceFromSurface)
    {
        if (IsDirection0D())
            return PositionToVector2D() +
                   egaProbeDirection.SetLength(distanceFromPosition);

        if (IsDirection1D())
            return PositionToVector2D() +
                   DirectionToVector2D().SetLength(distanceFromPosition) +
                   NormalDirectionToVector2D(distanceFromSurface);

        if (this is CGaFloat64Round round)
            return round.RoundSurfacePointToVector2D(
                egaProbeDirection,
                distanceFromSurface
            );

        return PositionToVector2D() +
               egaProbeDirection.SetLength(distanceFromPosition);
    }

    public LinFloat64Vector3D SurfacePointToVector3D(LinFloat64Vector3D egaProbeDirection, double distanceFromPosition, double distanceFromSurface)
    {
        if (IsDirection0D())
            return PositionToVector3D() +
                   egaProbeDirection.SetLength(distanceFromPosition);

        if (IsDirection1D())
            return PositionToVector3D() +
                   DirectionToVector3D().SetLength(distanceFromPosition) +
                   DirectionToVector3D().GetNormal(distanceFromSurface);

        if (this is CGaFloat64Round round)
            return round.RoundSurfacePointToVector3D(
                egaProbeDirection,
                distanceFromSurface
            );

        if (IsPlane)
            return PositionToVector3D() +
                   egaProbeDirection.ProjectOnBivector(DirectionToBivector3D()).SetLength(distanceFromPosition) +
                   NormalDirectionToVector3D(distanceFromSurface);

        return PositionToVector3D() +
               egaProbeDirection.SetLength(distanceFromPosition);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Direction ToDirection()
    {
        if (this is CGaFloat64Direction direction)
            return direction;

        return new CGaFloat64Direction(
            GeometricSpace,
            Weight,
            Direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Flat ToFlat()
    {
        if (this is CGaFloat64Flat flat)
            return flat;

        return new CGaFloat64Flat(
            GeometricSpace,
            Weight,
            Position,
            Direction
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Flat ToFlat(LinFloat64Vector2D egaPosition)
    {
        return ToFlat(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Flat ToFlat(LinFloat64Vector3D egaPosition)
    {
        return ToFlat(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Flat ToFlat(LinFloat64Vector egaPosition)
    {
        return ToFlat(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Flat ToFlat(XGaFloat64Vector egaPosition)
    {
        return ToFlat(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Flat ToFlat(CGaFloat64Blade egaPosition)
    {
        return new CGaFloat64Flat(
            GeometricSpace,
            Weight,
            egaPosition,
            Direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Tangent ToTangent()
    {
        if (this is CGaFloat64Tangent tangent)
            return tangent;

        return new CGaFloat64Tangent(
            GeometricSpace,
            Weight,
            Position,
            Direction
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Tangent ToTangent(LinFloat64Vector2D egaPosition)
    {
        return ToTangent(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Tangent ToTangent(LinFloat64Vector3D egaPosition)
    {
        return ToTangent(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Tangent ToTangent(LinFloat64Vector egaPosition)
    {
        return ToTangent(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Tangent ToTangent(XGaFloat64Vector egaPosition)
    {
        return ToTangent(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Tangent ToTangent(CGaFloat64Blade egaPosition)
    {
        return new CGaFloat64Tangent(
            GeometricSpace,
            Weight,
            egaPosition,
            Direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRound(double radiusSquared)
    {
        if (this is CGaFloat64Round round && round.RadiusSquared == radiusSquared)
            return round;

        return new CGaFloat64Round(
            GeometricSpace,
            Weight,
            radiusSquared,
            Position,
            Direction
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRound(LinFloat64Vector2D egaPosition, double radiusSquared)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRound(LinFloat64Vector3D egaPosition, double radiusSquared)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRound(LinFloat64Vector egaPosition, double radiusSquared)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRound(XGaFloat64Vector egaPosition, double radiusSquared)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRound(CGaFloat64Blade egaPosition, double radiusSquared)
    {
        return new CGaFloat64Round(
            GeometricSpace,
            Weight,
            radiusSquared,
            egaPosition,
            Direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRealRound(LinFloat64Vector2D egaPosition, double radius)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRealRound(LinFloat64Vector3D egaPosition, double radius)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRealRound(LinFloat64Vector egaPosition, double radius)
    {
        return ToRound(
            egaPosition,
            radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRealRound(XGaFloat64Vector egaPosition, double radius)
    {
        return ToRound(
            egaPosition,
            radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToRealRound(CGaFloat64Blade egaPosition, double radius)
    {
        return ToRound(
            egaPosition,
            radius * radius
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToImaginaryRound(LinFloat64Vector3D egaPosition, double radius)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            -radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Round ToImaginaryRound(XGaFloat64Vector egaPosition, double radius)
    {
        return ToRound(
            egaPosition,
            -radius * radius
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element TranslateBy(LinFloat64Vector2D egaVector)
    {
        return this switch
        {
            CGaFloat64Direction el => el,
            CGaFloat64Tangent el => el.TranslateBy(egaVector),
            CGaFloat64Flat el => el.TranslateBy(egaVector),
            CGaFloat64Round el => el.TranslateBy(egaVector),
            _ => EncodeOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element TranslateBy(LinFloat64Vector3D egaVector)
    {
        return this switch
        {
            CGaFloat64Direction el => el,
            CGaFloat64Tangent el => el.TranslateBy(egaVector),
            CGaFloat64Flat el => el.TranslateBy(egaVector),
            CGaFloat64Round el => el.TranslateBy(egaVector),
            _ => EncodeOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element TranslateBy(LinFloat64Vector egaVector)
    {
        return this switch
        {
            CGaFloat64Direction el => el,
            CGaFloat64Tangent el => el.TranslateBy(egaVector),
            CGaFloat64Flat el => el.TranslateBy(egaVector),
            CGaFloat64Round el => el.TranslateBy(egaVector),
            _ => EncodeOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element TranslateBy(XGaFloat64Vector egaVector)
    {
        return this switch
        {
            CGaFloat64Direction el => el,
            CGaFloat64Tangent el => el.TranslateBy(egaVector),
            CGaFloat64Flat el => el.TranslateBy(egaVector),
            CGaFloat64Round el => el.TranslateBy(egaVector),
            _ => EncodeOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element TranslateBy(CGaFloat64Blade egaVector)
    {
        return this switch
        {
            CGaFloat64Direction el => el,
            CGaFloat64Tangent el => el.TranslateBy(egaVector),
            CGaFloat64Flat el => el.TranslateBy(egaVector),
            CGaFloat64Round el => el.TranslateBy(egaVector),
            _ => EncodeOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement TranslateBy(Float64Path3D egaVector)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            egaVector.TimeRange,
            t => TranslateBy(egaVector.GetValue(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element ScaleBy(double scalingFactor)
    {
        return EncodeOpnsBlade().ScaleBy(scalingFactor).Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement ScaleBy(Float64ScalarSignal scalingFactor)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            scalingFactor.TimeRange,
            t => ScaleBy(scalingFactor.GetValue(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element RotateUsing(ILinFloat64Angle angle, LinFloat64Vector2D egaAxisPoint)
    {
        return EncodeOpnsBlade()
            .Rotate2DUsing(angle, egaAxisPoint)
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element RotateUsing(ILinFloat64Angle angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return EncodeOpnsBlade()
            .Rotate3DUsing(angle, egaAxisPoint, egaAxisVector)
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, LinFloat64Vector2D egaAxisPoint)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            angle.TimeRange,
            t => RotateUsing(
                angle.GetAngle(t),
                egaAxisPoint
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, Float64Path2D egaAxisPoint)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            angle.TimeRange
                .Intersect(egaAxisPoint.TimeRange),
            t => RotateUsing(
                angle.GetAngle(t),
                egaAxisPoint.GetValue(t)
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            angle.TimeRange,
            t => RotateUsing(
                angle.GetAngle(t),
                egaAxisPoint,
                egaAxisVector
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, Float64Path3D egaAxisPoint, Float64Path3D egaAxisVector)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            angle.TimeRange
                .Intersect(egaAxisPoint.TimeRange)
                .Intersect(egaAxisVector.TimeRange),
            t => RotateUsing(
                angle.GetAngle(t),
                egaAxisPoint.GetValue(t),
                egaAxisVector.GetValue(t)
            )
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element ReflectOn(CGaFloat64Element element2)
    {
        return EncodeOpnsBlade()
            .ReflectOpnsOn(element2.EncodeOpnsBlade())
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement ReflectOn(CGaFloat64ParametricElement element2)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            element2.ParameterRange,
            t => ReflectOn(element2.GetElement(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element ProjectOn(CGaFloat64Element element2)
    {
        return EncodeOpnsBlade()
            .ProjectOpnsOn(element2.EncodeOpnsBlade())
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement ProjectOn(CGaFloat64ParametricElement element2)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            element2.ParameterRange,
            t => ProjectOn(element2.GetElement(t))
        );
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ProjectPositionOnFlat(CGaFloat64Flat flat)
    {
        return PositionToOpnsFlatPoint()
            .ProjectOpnsOn(flat.EncodeOpnsBlade())
            .Decode.OpnsFlat.VGaPosition();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D ProjectPositionOnFlat2D(CGaFloat64Flat flat)
    {
        return PositionToOpnsFlatPoint()
            .ProjectOpnsOn(flat.EncodeOpnsBlade())
            .DecodeOpnsFlat.VGaPosition2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D ProjectPositionOnFlat3D(CGaFloat64Flat flat)
    {
        return PositionToOpnsFlatPoint()
            .ProjectOpnsOn(flat.EncodeOpnsBlade())
            .DecodeOpnsFlat.VGaPosition3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64Path2D ProjectPositionOnFlat2D(CGaFloat64ParametricElement flat)
    {
        return Float64ComputedPath2D.Finite(
            flat.ParameterRange,
            t =>
            {
                var el = flat.GetElement(t);

                return el is CGaFloat64Flat flatElement
                    ? ProjectPositionOnFlat2D(flatElement)
                    : LinFloat64Vector2D.Zero;
            }
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64Path3D ProjectPositionOnFlat3D(CGaFloat64ParametricElement flat)
    {
        return Float64ComputedPath3D.Finite(
            flat.ParameterRange,
            t =>
            {
                var el = flat.GetElement(t);

                return el is CGaFloat64Flat flatElement
                    ? ProjectPositionOnFlat3D(flatElement)
                    : LinFloat64Vector3D.Zero;
            }
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element Meet(CGaFloat64Element element2)
    {
        return element2.EncodeIpnsBlade()
            .Op(EncodeIpnsBlade())
            .Decode.IpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64ParametricElement Meet(CGaFloat64ParametricElement element2)
    {
        return CGaFloat64ParametricElement.Create(
            GeometricSpace,
            element2.ParameterRange,
            t => Meet(element2.GetElement(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element MapUsing(IXGaFloat64Outermorphism outerMorphism)
    {
        return EncodeOpnsBlade()
            .MapUsing(outerMorphism)
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Element MapUsing(CGaFloat64Versor versor)
    {
        return EncodeOpnsBlade()
            .MapUsing(versor)
            .Decode.OpnsElement();
    }



}