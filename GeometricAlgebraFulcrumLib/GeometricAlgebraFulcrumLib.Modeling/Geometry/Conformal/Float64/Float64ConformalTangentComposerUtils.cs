using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

using RealVector = Vector<double>;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(double positionX, double positionY)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(positionX, positionY),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(double positionX, double positionY, double positionZ)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(positionX, positionY, positionZ),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(params double[] position)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(LinFloat64Vector2D position)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(LinFloat64Vector3D position)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(LinFloat64Vector position)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(EuclideanSubspace position)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(double weight, LinFloat64Vector2D position)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(double weight, LinFloat64Vector3D position)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(double weight, LinFloat64Vector position)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPoint(double weight, EuclideanSubspace position)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            OneScalarBlade
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(double[] position, double[] direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(LinFloat64Vector position, LinFloat64Vector direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(RealVector position, RealVector direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(double weight, double[] position, double[] direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(double weight, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(double weight, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(double weight, LinFloat64Vector position, LinFloat64Vector direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLine(double weight, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(double[] point1, double[] point2)
    {
        return TangentLineFromPoints(
            point1.ToLinVector(),
            point1.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(EuclideanSubspace point1, EuclideanSubspace point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(double weight, double[] point1, double[] point2)
    {
        return TangentLineFromPoints(
            weight,
            point1.ToLinVector(),
            point1.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(double weight, LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(double weight, LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentLineFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2)
    {
        var position = (point1 + point2) / 2;
        var direction = point2 - point1;

        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlane(LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlane(LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlane(EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlane(double weight, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlane(double weight, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlane(double weight, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(double[] point1, double[] point2, double[] point3)
    {
        return TangentPlaneFromPoints(
            point1.ToLinVector(),
            point2.ToLinVector(),
            point3.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).Op(point3 - point2);

        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).Op(point3 - point2);

        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(LinFloat64Vector point1, LinFloat64Vector point2, LinFloat64Vector point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction =
            Encode.VGa.Vector(point2 - point1)
                .Op(Encode.VGa.Vector(point3 - point2));

        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            direction
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).GaOp(point3 - point2);

        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(double weight, double[] point1, double[] point2, double[] point3)
    {
        return TangentPlaneFromPoints(
            weight,
            point1.ToLinVector(),
            point2.ToLinVector(),
            point3.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(double weight, LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).Op(point3 - point2);

        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).Op(point3 - point2);

        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(double weight, LinFloat64Vector point1, LinFloat64Vector point2, LinFloat64Vector point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction =
            Encode.VGa.Vector(point2 - point1)
                .Op(Encode.VGa.Vector(point3 - point2));

        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            direction
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentPlaneFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        var position = (point1 + point2 + point3) / 3;
        var direction = (point2 - point1).GaOp(point3 - point2);

        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentVolume(double weight, LinFloat64Vector3D position, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent Tangent(EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent Tangent(Float64ConformalBlade position, Float64ConformalBlade direction)
    {
        return new Float64ConformalTangent(
            this,
            1,
            position,
            direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent Tangent(double weight, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent Tangent(double weight, Float64ConformalBlade position, Float64ConformalBlade direction)
    {
        return new Float64ConformalTangent(
            this,
            weight,
            position,
            direction
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromRowVectors(double[] position, double[,] directionVectors)
    {
        var direction = 
            EuclideanSpaceBase.SubspaceFromRows(directionVectors);

        return Tangent(
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromColumnVectors(double[] position, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors);

        return Tangent(
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(LinFloat64Vector2D position, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Tangent(
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(LinFloat64Vector3D position, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Tangent(
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(LinFloat64Vector position, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Tangent(
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(EuclideanSubspace position, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return Tangent(
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(EuclideanSubspace position, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return Tangent(
            1,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromRowVectors(double weight, double[] position, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromRows(directionVectors);

        return Tangent(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromColumnVectors(double weight, double[] position, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors);

        return Tangent(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(double weight, LinFloat64Vector2D position, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Tangent(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(double weight, LinFloat64Vector3D position, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Tangent(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(double weight, LinFloat64Vector position, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Tangent(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(double weight, EuclideanSubspace position, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return Tangent(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalTangent TangentFromVectors(double weight, EuclideanSubspace position, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return Tangent(
            weight,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }
}