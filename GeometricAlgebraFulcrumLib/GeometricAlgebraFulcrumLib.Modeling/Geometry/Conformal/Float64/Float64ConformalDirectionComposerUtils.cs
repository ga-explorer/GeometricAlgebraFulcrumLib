using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Tuples;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionScalar(double weight, double direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.Scalar(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionScalar(double weight, IntegerSign direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.Scalar(direction.ToFloat64())
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(double directionX, double directionY)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Vector(directionX, directionY)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(double directionX, double directionY, double directionZ)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Vector(directionX, directionY, directionZ)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(params double[] direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(LinFloat64Vector2D direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(LinFloat64Vector3D direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(LinFloat64Vector direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(RealVector direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(EuclideanSubspace direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Vector(direction)
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(double weight, LinFloat64Vector2D direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(double weight, LinFloat64Vector3D direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(double weight, LinFloat64Vector direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionLine(double weight, EuclideanSubspace direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Vector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionPlane(LinFloat64Bivector2D direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionPlane(LinFloat64Bivector3D direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionPlane(EuclideanSubspace direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Bivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionPlane(double weight, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionPlane(double weight, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionPlane(double weight, EuclideanSubspace direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionVolume(double weight, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Trivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection Direction(EuclideanSubspace direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection Direction(Float64ConformalBlade direction)
    {
        return new Float64ConformalDirection(
            this,
            1,
            direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection Direction(double weight, EuclideanSubspace direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection Direction(double weight, Float64ConformalBlade direction)
    {
        return new Float64ConformalDirection(
            this,
            weight,
            direction
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromColumnVectors(double[,] directionVectors)
    {
        return Direction(
            1,
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromRowVectors(double[,] directionVectors)
    {
        return Direction(
            1,
            EuclideanSpaceBase.SubspaceFromRows(directionVectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(params LinFloat64Vector2D[] directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToMathNetDenseVector());

        return Direction(
            1,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(params LinFloat64Vector3D[] directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToMathNetDenseVector());

        return Direction(
            1,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(params LinFloat64Vector[] directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToMathNetVector());

        return Direction(
            1,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(params EuclideanSubspace[] directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToVector());

        return Direction(
            1,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(IEnumerable<EuclideanSubspace> directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToVector());

        return Direction(
            1,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromColumnVectors(double weight, double[,] directionVectors)
    {
        return Direction(
            weight,
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromRowVectors(double weight, double[,] directionVectors)
    {
        return Direction(
            weight,
            EuclideanSpaceBase.SubspaceFromRows(directionVectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(double weight, params LinFloat64Vector2D[] directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToMathNetVector());

        return Direction(
            weight,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(double weight, params LinFloat64Vector3D[] directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToMathNetVector());

        return Direction(
            weight,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(double weight, params LinFloat64Vector[] directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToMathNetVector());

        return Direction(
            weight,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(double weight, params EuclideanSubspace[] directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToVector());

        return Direction(
            weight,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalDirection DirectionFromVectors(double weight, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var vectors =
            directionVectors.Select(v => v.ToVector());

        return Direction(
            weight,
            EuclideanSpaceBase.Subspace(vectors)
        );
    }
}