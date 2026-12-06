using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(double positionX, double positionY)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(positionX, positionY),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(double positionX, double positionY, double positionZ)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(positionX, positionY, positionZ),
            OneScalarBlade
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(params double[] position)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(LinFloat64Vector2D position)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(LinFloat64Vector3D position)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(LinFloat64Vector position)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(EuclideanSubspace position)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(double weight, LinFloat64Vector2D position)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(double weight, LinFloat64Vector3D position)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(double weight, LinFloat64Vector position)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPoint(double weight, EuclideanSubspace position)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(double[] position, double[] direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(LinFloat64Vector position, LinFloat64Vector direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(RealVector position, RealVector direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(double weight, double[] position, double[] direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(double weight, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(double weight, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(double weight, LinFloat64Vector position, LinFloat64Vector direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLine(double weight, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(double[] point1, double[] point2)
    {
        var position = point1.VectorAdd(point2).VectorDivide(2);
        var direction = point2.VectorSubtract(point1);

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(EuclideanSubspace point1, EuclideanSubspace point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(double weight, double[] point1, double[] point2)
    {
        var position = point1.VectorAdd(point2).VectorDivide(2);
        var direction = point2.VectorSubtract(point1);

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(double weight, LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(double weight, LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatLineFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane3D(double[] position, double[] normal)
    {
        position.ValidateLength(3);  
        normal.ValidateLength(3); 

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(normal.ToLinVector3D().NormalToUnitDirection3D())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(LinFloat64Vector3D position, LinFloat64Vector3D normal)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(normal.NormalToUnitDirection3D())
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane3D(double distance, double[] normal)
    {
        return FlatPlane(distance, normal.ToLinVector3D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(double distance, LinFloat64Vector3D normal)
    {
        var position = normal.SetLength(distance);
        var direction = normal.NormalToUnitDirection3D();

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane3D(double weight, double distance, double[] normal)
    {
        return FlatPlane(weight, distance, normal.ToLinVector3D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(double weight, double distance, LinFloat64Vector3D normal)
    {
        var position = normal.SetLength(distance);
        var direction = normal.NormalToUnitDirection3D();

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlaneFromPoints(double[] point1, double[] point2, double[] point3)
    {
        var position = 
            point1.VectorAdd(point2).VectorAdd(point3).VectorDivide(3);

        var u1 = point2.VectorSubtract(point1).ToMathNetDenseVector();
        var u2 = point3.VectorSubtract(point2).ToMathNetDenseVector();

        var direction = 
            EuclideanSpaceBase.Subspace([u1, u2]);

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlaneFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).Op(point3 - point2);

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlaneFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).Op(point3 - point2);

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlaneFromPoints(EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).GaOp(point3 - point2);

        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlaneFromPoints(double weight, double[] point1, double[] point2, double[] point3)
    {
        var position =
            point1.VectorAdd(point2).VectorAdd(point3).VectorDivide(3);

        var u1 = point2.VectorSubtract(point1).ToMathNetDenseVector();
        var u2 = point3.VectorSubtract(point2).ToMathNetDenseVector();

        var direction =
            EuclideanSpaceBase.Subspace([u1, u2]);

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlaneFromPoints(double weight, LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).Op(point3 - point2);

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlaneFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).Op(point3 - point2);

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlaneFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).GaOp(point3 - point2);

        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatVolume(LinFloat64Vector3D position)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatVolume(LinFloat64Vector3D position, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(double weight, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(double weight, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatPlane(double weight, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatVolume(double weight, LinFloat64Vector3D position, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(Float64ConformalBlade position, Float64ConformalBlade direction)
    {
        return new Float64ConformalFlat(
            this,
            1,
            position,
            direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(double weight, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat Flat(double weight, Float64ConformalBlade position, Float64ConformalBlade direction)
    {
        return new Float64ConformalFlat(
            this,
            weight,
            position,
            direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(LinFloat64Vector2D position, params LinFloat64Vector2D[] directionVectors)
    {
        var direction = 
            EuclideanSpaceBase.Subspace(
            directionVectors.Select(v => v.ToMathNetDenseVector())
        );

        return Flat(
            1,
            Encode.VGa.Vector(position),
            direction.EncodeVGaBlade(this)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(LinFloat64Vector3D position, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToMathNetDenseVector())
            );

        return Flat(
            1,
            Encode.VGa.Vector(position),
            direction.EncodeVGaBlade(this)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(LinFloat64Vector position, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToMathNetVector())
            );

        return Flat(
            1,
            Encode.VGa.Vector(position),
            direction.EncodeVGaBlade(this)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(EuclideanSubspace position, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToVector())
            );

        return Flat(
            1,
            position,
            direction
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(EuclideanSubspace position, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToVector())
            );

        return Flat(
            1,
            position,
            direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(double weight, LinFloat64Vector2D position, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToMathNetDenseVector())
            );

        return Flat(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(double weight, LinFloat64Vector3D position, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToMathNetVector())
            );

        return Flat(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(double weight, LinFloat64Vector position, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToMathNetVector())
            );

        return Flat(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(double weight, EuclideanSubspace position, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToVector())
            );

        return Flat(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromVectors(double weight, EuclideanSubspace position, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(
                directionVectors.Select(v => v.ToVector())
            );

        return Flat(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromPoints(double weight, params LinFloat64Vector2D[] egaPoints)
    {
        return Encode.OpnsFlat.FlatFromPoints(
                (IReadOnlyList<RealVector>)egaPoints.SelectToArray(p => p.ToMathNetVector())
            ).DecodeOpnsFlat.Flat();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromPoints(double weight, params LinFloat64Vector3D[] egaPoints)
    {
        return Encode.OpnsFlat.FlatFromPoints(
                (IReadOnlyList<RealVector>)egaPoints.SelectToArray(p => p.ToMathNetVector())
            ).DecodeOpnsFlat.Flat();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromPoints(double weight, params LinFloat64Vector[] egaPoints)
    {
        return Encode.OpnsFlat.FlatFromPoints(
                (IReadOnlyList<RealVector>)egaPoints.SelectToArray(p => p.ToMathNetVector())
            )
            .DecodeOpnsFlat.Flat();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromPoints(double weight, params EuclideanSubspace[] egaPoints)
    {
        return Encode.OpnsFlat.FlatFromPoints((IReadOnlyList<RealVector>)egaPoints.Select(p => p.ToVector()).ToArray())
            .DecodeOpnsFlat.Flat();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalFlat FlatFromPoints(double weight, IReadOnlyList<EuclideanSubspace> egaPoints)
    {
        return Encode.OpnsFlat.FlatFromPoints((IReadOnlyList<RealVector>)egaPoints.Select(p => p.ToVector()).ToArray())
            .DecodeOpnsFlat.Flat();
    }
}