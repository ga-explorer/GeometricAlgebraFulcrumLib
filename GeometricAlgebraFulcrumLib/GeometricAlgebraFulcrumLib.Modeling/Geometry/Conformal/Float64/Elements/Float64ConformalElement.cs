using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Geometry;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Spaces;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Versors;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Scalars.Float64.Angles;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors2D.Float64.Basic;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Trajectories.Vectors3D.Float64.Basic;
using MathNet.Numerics.LinearAlgebra;
using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;

// ReSharper disable CompareOfFloatsByEqualityOperator

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

using RealVector = Vector<double>;

public abstract class Float64ConformalElement :
    IAlgebraicElement
{
    public Float64ConformalElementSpecs Specs { get; }

    public double Weight
    {
        get;
        set => field = value.IsValid() && value >= 0
            ? value
            : throw new InvalidOperationException();
    } = 1d;

    public abstract Float64ConformalBlade Position { get; }

    public Float64ConformalBlade Attitude { get; }

    public Float64ConformalBlade AttitudeNormal { get; }

    public abstract double RadiusSquared { get; set; }

    public double RealRadius
        => RadiusSquared.SqrtOfAbs();

    public double RealRadiusSquared
        => RadiusSquared.Abs();


    public Float64ConformalSpace GeometricSpace
        => Specs.GeometricSpace;

    public QuadraticSpaceBasisSpecs BasisSpecs
        => Specs.GeometricSpace.BasisSpecs;

    public Float64ConformalVisualizer Visualizer
        => GeometricSpace switch
        {
            Float64ConformalSpace4D space => space.Visualizer,
            Float64ConformalSpace5D space => space.Visualizer,
            _ => throw new InvalidOperationException()
        };

    public int VSpaceDimensions
        => GeometricSpace.VSpaceDimensions;

    public CGaBladeKind Kind
        => Specs.Kind;

    public CGaBladeEncoding Encoding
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
        => Attitude.Grade == 0;

    public bool IsLine
        => !IsRound && Attitude.Grade == 1;

    public bool IsPlane
        => !IsRound && Attitude.Grade == 2;

    public bool IsVolume
        => !IsRound && Attitude.Grade == 3;

    public bool IsDirectionPoint
        => IsDirection && Attitude.Grade == 0;

    public bool IsDirectionLine
        => IsDirection && Attitude.Grade == 1;

    public bool IsDirectionPlane
        => IsDirection && Attitude.Grade == 2;

    public bool IsDirectionVolume
        => IsDirection && Attitude.Grade == 3;

    public bool IsDirectionHyperPlane
        => IsDirection && Attitude.Grade == VSpaceDimensions - 2;

    public bool IsTangentPoint
        => IsTangent && Attitude.Grade == 0;

    public bool IsTangentLine
        => IsTangent && Attitude.Grade == 1;

    public bool IsTangentPlane
        => IsTangent && Attitude.Grade == 2;

    public bool IsTangentVolume
        => IsTangent && Attitude.Grade == 3;

    public bool IsTangentHyperPlane
        => IsTangent && Attitude.Grade == VSpaceDimensions - 2;

    public bool IsFlatPoint
        => IsFlat && Attitude.Grade == 0;

    public bool IsFlatLine
        => IsFlat && Attitude.Grade == 1;

    public bool IsFlatPlane
        => IsFlat && Attitude.Grade == 2;

    public bool IsFlatVolume
        => IsFlat && Attitude.Grade == 3;

    public bool IsFlatHyperPlane
        => IsFlat && Attitude.Grade == VSpaceDimensions - 2;

    public bool IsRoundPoint
        => IsRound && Attitude.Grade == 0;

    public bool IsRoundPointPair
        => IsRound && Attitude.Grade == 1;

    public bool IsRoundCircle
        => IsRound && Attitude.Grade == 2;

    public bool IsRoundSphere
        => IsRound && Attitude.Grade == 3;

    public bool IsRoundHyperSphere
        => IsRound && Attitude.Grade == VSpaceDimensions - 2;

    public bool IsRealRoundPointPair
        => IsRound && Attitude.Grade == 1 && RadiusSquared > 0;

    public bool IsRealRoundCircle
        => IsRound && Attitude.Grade == 2 && RadiusSquared > 0;

    public bool IsRealRoundSphere
        => IsRound && Attitude.Grade == 3 && RadiusSquared > 0;

    public bool IsRealRoundHyperSphere
        => IsRound && Attitude.Grade == VSpaceDimensions - 2 && RadiusSquared > 0;

    public bool IsImaginaryRoundPointPair
        => IsRound && Attitude.Grade == 1 && RadiusSquared < 0;

    public bool IsImaginaryRoundCircle
        => IsRound && Attitude.Grade == 2 && RadiusSquared < 0;

    public bool IsImaginaryRoundSphere
        => IsRound && Attitude.Grade == 3 && RadiusSquared < 0;

    public bool IsImaginaryRoundHyperSphere
        => IsRound && Attitude.Grade == VSpaceDimensions - 2 && RadiusSquared < 0;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected Float64ConformalElement(Float64ConformalSpace cgaGeometricSpace, CGaBladeKind kind, CanonicalCGaBladeComponents components)
        : this(
            cgaGeometricSpace, 
            kind, 
            components.GetWeight(), 
            cgaGeometricSpace.Blade(components.GetCGaAttitude()),
            cgaGeometricSpace.Blade(components.GetCGaNormal())
        )
    {
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected Float64ConformalElement(Float64ConformalSpace cgaGeometricSpace, CGaBladeKind kind, double weight, Float64ConformalBlade attitude, Float64ConformalBlade attitudeNormal)
    {
        Debug.Assert(
            attitude.IsVGaBlade()
        );

        var attitudeNorm = attitude.Norm();
        var attitudeNormalNorm = attitudeNormal.Norm();
        if (weight.IsValid() && !weight.IsNearZero() && !attitudeNorm.IsNearZero() && !attitudeNormalNorm.IsNearZero())
        {
            Weight = weight;
            Attitude = attitude.Divide(attitudeNorm);
            AttitudeNormal = attitudeNormal.Divide(attitudeNormalNorm);
        }
        else
        {
            Weight = 0d;
            Attitude = cgaGeometricSpace.OneScalarBlade;
            AttitudeNormal = cgaGeometricSpace.OneScalarBlade;
        }

        Specs = new Float64ConformalElementSpecs(
            cgaGeometricSpace,
            kind,
            CGaBladeEncoding.VGa,
            Attitude.Grade
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public abstract bool IsValid();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAttitude0D()
    {
        return Attitude.Grade == 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAttitude1D()
    {
        return Attitude.Grade == 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAttitude2D()
    {
        return Attitude.Grade == 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAttitude3D()
    {
        return Attitude.Grade == 3;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAttitude4D()
    {
        return Attitude.Grade == 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsAttitudeOfGrade(int grade)
    {
        return Attitude.Grade == grade;
    }


    public abstract bool IsSameElement(Float64ConformalElement element2, bool ignoreWeight = false);

    public abstract CanonicalCGaBladeComponents ToEuclideanComponents();

    public abstract Float64ConformalBlade EncodeAsOpnsBlade();

    public abstract Float64ConformalBlade EncodeAsIpnsBlade();


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PositionToHGaPoint()
    {
        return Position.VGaVectorToHGaPoint();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PositionToPGaPoint()
    {
        return Position.VGaVectorToPGaPoint();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PositionToOpnsFlatPoint()
    {
        return Position.VGaVectorToOpnsFlatPoint();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PositionToIpnsPoint()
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
    public LinFloat64Vector PositionToVectorNd()
    {
        return Position.Decode.VGaDirection.VectorNd();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionToMinkowskiVector()
    {
        return Position.MinkowskiVector;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PositionToEuclideanVector()
    {
        return Position.Decode.VGaDirection.Vector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace PositionToMinkowskiSubspace()
    {
        return Position.MinkowskiSubspaceBase;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace PositionToEuclideanSubspace()
    {
        return Position.Decode.VGaDirection.EuclideanSubspace();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[] PositionToArray1D()
    {
        return Position.Decode.VGaDirection.VectorNd().ToScalarArray(VSpaceDimensions - 2);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D AttitudeToVector2D()
    {
        return Attitude.Decode.VGaDirection.Vector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D AttitudeToVector2D(double length)
    {
        return Attitude.Decode.VGaDirection.Vector2D().SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D AttitudeToVector3D()
    {
        return Attitude.Decode.VGaDirection.Vector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D AttitudeToVector3D(double length)
    {
        return Attitude.Decode.VGaDirection.Vector3D().SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector AttitudeToVector()
    {
        return Attitude.Decode.VGaDirection.VectorNd();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeToEuclideanSubspace()
    {
        return Attitude.Decode.VGaDirection.EuclideanSubspace();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeToMinkowskiSubspace()
    {
        return Attitude.MinkowskiSubspaceBase;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[] AttitudeToVectorArray1D()
    {
        return Attitude.Decode.VGaDirection.VectorNd().ToScalarArray(VSpaceDimensions - 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector2D AttitudeToBivector2D()
    {
        return Attitude.Decode.VGaDirection.Bivector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector3D AttitudeToBivector3D()
    {
        return Attitude.Decode.VGaDirection.Bivector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3D AttitudeToTrivector3D()
    {
        return Attitude.Decode.VGaDirection.Trivector3D();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector2D> AttitudeToVectors2D()
    {
        return Attitude.Decode.VGaDirection.BasisVectors2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector3D> AttitudeToVectors3D()
    {
        return Attitude.Decode.VGaDirection.BasisVectors3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector> AttitudeToVectorsNd()
    {
        return Attitude.Decode.VGaDirection.BasisVectorsNd();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<RealVector> AttitudeToVectors()
    {
        return Attitude.Decode.VGaDirection.BasisVectors();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] AttitudeToColumnsArray2D()
    {
        return Attitude.Decode.VGaDirection.BasisVectors().ColumnsToArray2D(VSpaceDimensions - 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> AttitudeToVGaVectorBlades()
    {
        return Attitude.Decode.VGaDirection.BasisVectorsAsVGaBlades();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D AttitudeNormalToVector2D()
    {
        GeometricSpace.ValidateIs4D();

        return AttitudeNormal.Decode.VGaDirection.Vector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D AttitudeNormalToVector2D(double length)
    {
        GeometricSpace.ValidateIs4D();

        return AttitudeNormal.Decode.VGaDirection.Vector2D().SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D AttitudeNormalToVector3D()
    {
        return AttitudeNormal.Decode.VGaDirection.Vector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D AttitudeNormalToVector3D(double length)
    {
        return AttitudeNormal.Decode.VGaDirection.Vector3D().SetLength(length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector AttitudeNormalToVectorNd()
    {
        return AttitudeNormal.Decode.VGaDirection.VectorNd();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[] AttitudeNormalToVectorArray1D()
    {
        return AttitudeNormal.Decode.VGaDirection.VectorNd().ToScalarArray(VSpaceDimensions - 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalToEuclideanSubspace()
    {
        return AttitudeNormal.Decode.VGaDirection.EuclideanSubspace();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace AttitudeNormalToMinkowskiSubspace()
    {
        return AttitudeNormal.MinkowskiSubspaceBase;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector2D AttitudeNormalToBivector2D()
    {
        return AttitudeNormal.Decode.VGaDirection.Bivector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Bivector3D AttitudeNormalToBivector3D()
    {
        return AttitudeNormal.Decode.VGaDirection.Bivector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalToXGaBivector()
    {
        return AttitudeNormal.Decode.VGaDirection.Bivector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Trivector3D AttitudeNormalToTrivector3D()
    {
        return AttitudeNormal.Decode.VGaDirection.Trivector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public EuclideanSubspace AttitudeNormalToXGaKVector()
    {
        return AttitudeNormal.Decode.VGaDirection.EuclideanSubspace();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector2D> AttitudeNormalToVectors2D()
    {
        return AttitudeNormal.Decode.VGaDirection.BasisVectors2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector3D> AttitudeNormalToVectors3D()
    {
        return AttitudeNormal.Decode.VGaDirection.BasisVectors3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<LinFloat64Vector> AttitudeNormalToVectorsNd()
    {
        return AttitudeNormal.Decode.VGaDirection.BasisVectorsNd();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<RealVector> AttitudeNormalToVectors()
    {
        return AttitudeNormal.Decode.VGaDirection.BasisVectors();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double[,] AttitudeNormalToColumnsArray2D()
    {
        return AttitudeNormal.Decode.VGaDirection.BasisVectors().ColumnsToArray2D(VSpaceDimensions - 2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IReadOnlyList<Float64ConformalBlade> AttitudeNormalToVGaVectorBlades()
    {
        return AttitudeNormal.Decode.VGaDirection.BasisVectorsAsVGaBlades();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionParallelTo(LinFloat64Vector2D egaVector)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaOp(Attitude.MinkowskiSubspaceBase)
            .IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionParallelTo(LinFloat64Vector3D egaVector)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaOp(Attitude.MinkowskiSubspaceBase)
            .IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionParallelTo(LinFloat64Vector egaVector)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaOp(Attitude.MinkowskiSubspaceBase)
            .IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionParallelTo(EuclideanSubspace egaVector)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiSubspace(egaVector)
            .GaOp(Attitude.MinkowskiSubspaceBase)
            .IsZero();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOrthogonalTo(LinFloat64Vector2D egaVector)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaLcp(Attitude.MinkowskiSubspaceBase)
            .IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOrthogonalTo(LinFloat64Vector3D egaVector)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaLcp(Attitude.MinkowskiSubspaceBase)
            .IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOrthogonalTo(LinFloat64Vector egaVector)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaLcp(Attitude.MinkowskiSubspaceBase)
            .IsZero();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionOrthogonalTo(EuclideanSubspace egaVector)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiSubspace(egaVector)
            .GaLcp(Attitude.MinkowskiSubspaceBase)
            .IsZero();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearParallelTo(LinFloat64Vector2D egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaOp(Attitude.MinkowskiSubspaceBase)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearParallelTo(LinFloat64Vector3D egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaOp(Attitude.MinkowskiSubspaceBase)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearParallelTo(LinFloat64Vector egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaOp(Attitude.MinkowskiSubspaceBase)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearParallelTo(EuclideanSubspace egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiSubspace(egaVector)
            .GaOp(Attitude.MinkowskiSubspaceBase)
            .IsNearZero(tolerance);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearOrthogonalTo(LinFloat64Vector2D egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaLcp(Attitude.MinkowskiSubspaceBase)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearOrthogonalTo(LinFloat64Vector3D egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaLcp(Attitude.MinkowskiSubspaceBase)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearOrthogonalTo(LinFloat64Vector egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiVectorSubspace(egaVector)
            .GaLcp(Attitude.MinkowskiSubspaceBase)
            .IsNearZero(tolerance);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsDirectionNearOrthogonalTo(EuclideanSubspace egaVector, double tolerance = Float64Utils.DefaultTolerance)
    {
        return GeometricSpace
            .Encode.VGa.MinkowskiSubspace(egaVector)
            .GaLcp(Attitude.MinkowskiSubspaceBase)
            .IsNearZero(tolerance);
    }


    public LinFloat64Vector2D SurfacePointToVector2D(LinFloat64Vector2D egaProbeDirection, double distanceFromPosition, double distanceFromSurface)
    {
        if (IsAttitude0D())
            return PositionToVector2D() +
                   egaProbeDirection.SetLength(distanceFromPosition);

        if (IsAttitude1D())
            return PositionToVector2D() +
                   AttitudeToVector2D().SetLength(distanceFromPosition) +
                   AttitudeNormalToVector2D(distanceFromSurface);

        if (this is Float64ConformalRound round)
            return round.RoundSurfacePointToVector2D(
                egaProbeDirection,
                distanceFromSurface
            );

        return PositionToVector2D() +
               egaProbeDirection.SetLength(distanceFromPosition);
    }

    public LinFloat64Vector3D SurfacePointToVector3D(LinFloat64Vector3D egaProbeDirection, double distanceFromPosition, double distanceFromSurface)
    {
        if (IsAttitude0D())
            return PositionToVector3D() +
                   egaProbeDirection.SetLength(distanceFromPosition);

        if (IsAttitude1D())
            return PositionToVector3D() +
                   AttitudeToVector3D().SetLength(distanceFromPosition) +
                   AttitudeToVector3D().GetNormal(distanceFromSurface);

        if (this is Float64ConformalRound round)
            return round.RoundSurfacePointToVector3D(
                egaProbeDirection,
                distanceFromSurface
            );

        if (IsPlane)
            return PositionToVector3D() +
                   egaProbeDirection.ProjectOnBivector(AttitudeToBivector3D()).SetLength(distanceFromPosition) +
                   AttitudeNormalToVector3D(distanceFromSurface);

        return PositionToVector3D() +
               egaProbeDirection.SetLength(distanceFromPosition);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection ToDirection()
    {
        if (this is Float64ConformalDirection direction)
            return direction;

        return new Float64ConformalDirection(
            GeometricSpace,
            Weight,
            Attitude,
            AttitudeNormal
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat ToFlat()
    {
        if (this is Float64ConformalFlat flat)
            return flat;

        return new Float64ConformalFlat(
            GeometricSpace,
            Weight,
            Position,
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat ToFlat(LinFloat64Vector2D egaPosition)
    {
        return ToFlat(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat ToFlat(LinFloat64Vector3D egaPosition)
    {
        return ToFlat(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat ToFlat(LinFloat64Vector egaPosition)
    {
        return ToFlat(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat ToFlat(EuclideanSubspace egaPosition)
    {
        return ToFlat(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat ToFlat(Float64ConformalBlade egaPosition)
    {
        return new Float64ConformalFlat(
            GeometricSpace,
            Weight,
            egaPosition,
            Attitude,
            AttitudeNormal
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent ToTangent()
    {
        if (this is Float64ConformalTangent tangent)
            return tangent;

        return new Float64ConformalTangent(
            GeometricSpace,
            Weight,
            Position,
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent ToTangent(LinFloat64Vector2D egaPosition)
    {
        return ToTangent(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent ToTangent(LinFloat64Vector3D egaPosition)
    {
        return ToTangent(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent ToTangent(LinFloat64Vector egaPosition)
    {
        return ToTangent(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent ToTangent(EuclideanSubspace egaPosition)
    {
        return ToTangent(
            GeometricSpace.Encode.VGa.Vector(egaPosition)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent ToTangent(Float64ConformalBlade egaPosition)
    {
        return new Float64ConformalTangent(
            GeometricSpace,
            Weight,
            egaPosition,
            Attitude,
            AttitudeNormal
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRound(double radiusSquared)
    {
        if (this is Float64ConformalRound round && round.RadiusSquared == radiusSquared)
            return round;

        return new Float64ConformalRound(
            GeometricSpace,
            Weight,
            radiusSquared,
            Position,
            Attitude,
            AttitudeNormal
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRound(LinFloat64Vector2D egaPosition, double radiusSquared)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRound(LinFloat64Vector3D egaPosition, double radiusSquared)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRound(LinFloat64Vector egaPosition, double radiusSquared)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRound(EuclideanSubspace egaPosition, double radiusSquared)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radiusSquared
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRound(Float64ConformalBlade egaPosition, double radiusSquared)
    {
        return new Float64ConformalRound(
            GeometricSpace,
            Weight,
            radiusSquared,
            egaPosition,
            Attitude,
            AttitudeNormal
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRealRound(LinFloat64Vector2D egaPosition, double radius)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRealRound(LinFloat64Vector3D egaPosition, double radius)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRealRound(LinFloat64Vector egaPosition, double radius)
    {
        return ToRound(
            egaPosition,
            radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRealRound(EuclideanSubspace egaPosition, double radius)
    {
        return ToRound(
            egaPosition,
            radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToRealRound(Float64ConformalBlade egaPosition, double radius)
    {
        return ToRound(
            egaPosition,
            radius * radius
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToImaginaryRound(LinFloat64Vector3D egaPosition, double radius)
    {
        return ToRound(
            GeometricSpace.Encode.VGa.Vector(egaPosition),
            -radius * radius
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ToImaginaryRound(EuclideanSubspace egaPosition, double radius)
    {
        return ToRound(
            egaPosition,
            -radius * radius
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement TranslateBy(LinFloat64Vector2D egaVector)
    {
        return this switch
        {
            Float64ConformalDirection el => el,
            Float64ConformalTangent el => el.TranslateBy(egaVector),
            Float64ConformalFlat el => el.TranslateBy(egaVector),
            Float64ConformalRound el => el.TranslateBy(egaVector),
            _ => EncodeAsOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement TranslateBy(LinFloat64Vector3D egaVector)
    {
        return this switch
        {
            Float64ConformalDirection el => el,
            Float64ConformalTangent el => el.TranslateBy(egaVector),
            Float64ConformalFlat el => el.TranslateBy(egaVector),
            Float64ConformalRound el => el.TranslateBy(egaVector),
            _ => EncodeAsOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement TranslateBy(LinFloat64Vector egaVector)
    {
        return this switch
        {
            Float64ConformalDirection el => el,
            Float64ConformalTangent el => el.TranslateBy(egaVector),
            Float64ConformalFlat el => el.TranslateBy(egaVector),
            Float64ConformalRound el => el.TranslateBy(egaVector),
            _ => EncodeAsOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement TranslateBy(EuclideanSubspace egaVector)
    {
        return this switch
        {
            Float64ConformalDirection el => el,
            Float64ConformalTangent el => el.TranslateBy(egaVector),
            Float64ConformalFlat el => el.TranslateBy(egaVector),
            Float64ConformalRound el => el.TranslateBy(egaVector),
            _ => EncodeAsOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement TranslateBy(Float64ConformalBlade egaVector)
    {
        return this switch
        {
            Float64ConformalDirection el => el,
            Float64ConformalTangent el => el.TranslateBy(egaVector),
            Float64ConformalFlat el => el.TranslateBy(egaVector),
            Float64ConformalRound el => el.TranslateBy(egaVector),
            _ => EncodeAsOpnsBlade().TranslateBy(egaVector).Decode.OpnsElement()
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement TranslateBy(Float64Path3D egaVector)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            egaVector.TimeRange,
            t => TranslateBy(egaVector.GetValue(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement ScaleBy(double scalingFactor)
    {
        return EncodeAsOpnsBlade().ScaleBy(scalingFactor).Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ScaleBy(Float64ScalarSignal scalingFactor)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            scalingFactor.TimeRange,
            t => ScaleBy(scalingFactor.GetValue(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement RotateUsing(ILinFloat64Angle angle, LinFloat64Vector2D egaAxisPoint)
    {
        return EncodeAsOpnsBlade()
            .Rotate2DUsing(angle, egaAxisPoint)
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement RotateUsing(ILinFloat64Angle angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return EncodeAsOpnsBlade()
            .Rotate3DUsing(angle, egaAxisPoint, egaAxisVector)
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, LinFloat64Vector2D egaAxisPoint)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            angle.TimeRange,
            t => RotateUsing(
                angle.GetAngle(t),
                egaAxisPoint
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, Float64Path2D egaAxisPoint)
    {
        return Float64ConformalParametricElement.Create(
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
    public Float64ConformalParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, LinFloat64Vector3D egaAxisPoint, LinFloat64Vector3D egaAxisVector)
    {
        return Float64ConformalParametricElement.Create(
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
    public Float64ConformalParametricElement RotateUsing(LinFloat64PolarAngleTimeSignal angle, Float64Path3D egaAxisPoint, Float64Path3D egaAxisVector)
    {
        return Float64ConformalParametricElement.Create(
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
    public Float64ConformalElement ReflectOn(Float64ConformalElement element2)
    {
        return EncodeAsOpnsBlade()
            .ReflectOpnsIn(element2.EncodeAsOpnsBlade())
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ReflectOn(Float64ConformalParametricElement element2)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            element2.ParameterRange,
            t => ReflectOn(element2.GetElement(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement ProjectOn(Float64ConformalElement element2)
    {
        return EncodeAsOpnsBlade()
            .ProjectOpnsOn(element2.EncodeAsOpnsBlade())
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement ProjectOn(Float64ConformalParametricElement element2)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            element2.ParameterRange,
            t => ProjectOn(element2.GetElement(t))
        );
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ProjectPositionOnFlat(Float64ConformalFlat flat)
    {
        return PositionToOpnsFlatPoint()
            .ProjectOpnsOn(flat.EncodeAsOpnsBlade())
            .Decode.OpnsFlat.Position();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector2D ProjectPositionOnFlat2D(Float64ConformalFlat flat)
    {
        return PositionToOpnsFlatPoint()
            .ProjectOpnsOn(flat.EncodeAsOpnsBlade())
            .DecodeOpnsFlat
            .PositionVector()
            .ToVector2D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public LinFloat64Vector3D ProjectPositionOnFlat3D(Float64ConformalFlat flat)
    {
        return PositionToOpnsFlatPoint()
            .ProjectOpnsOn(flat.EncodeAsOpnsBlade())
            .DecodeOpnsFlat
            .PositionVector()
            .ToVector3D();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64Path2D ProjectPositionOnFlat2D(Float64ConformalParametricElement flat)
    {
        return Float64ComputedPath2D.Finite(
            flat.ParameterRange,
            t =>
            {
                var el = flat.GetElement(t);

                return el is Float64ConformalFlat flatElement
                    ? ProjectPositionOnFlat2D(flatElement)
                    : LinFloat64Vector2D.Zero;
            }
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64Path3D ProjectPositionOnFlat3D(Float64ConformalParametricElement flat)
    {
        return Float64ComputedPath3D.Finite(
            flat.ParameterRange,
            t =>
            {
                var el = flat.GetElement(t);

                return el is Float64ConformalFlat flatElement
                    ? ProjectPositionOnFlat3D(flatElement)
                    : LinFloat64Vector3D.Zero;
            }
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement Meet(Float64ConformalElement element2)
    {
        return element2.EncodeAsIpnsBlade()
            .Op(EncodeAsIpnsBlade())
            .Decode.IpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalParametricElement Meet(Float64ConformalParametricElement element2)
    {
        return Float64ConformalParametricElement.Create(
            GeometricSpace,
            element2.ParameterRange,
            t => Meet(element2.GetElement(t))
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement MapUsing(RealMatrix outerMorphism)
    {
        return EncodeAsOpnsBlade()
            .MapUsing(outerMorphism)
            .Decode.OpnsElement();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalElement MapUsing(Float64ConformalVersor versor)
    {
        return EncodeAsOpnsBlade()
            .MapUsing(versor)
            .Decode.OpnsElement();
    }



}