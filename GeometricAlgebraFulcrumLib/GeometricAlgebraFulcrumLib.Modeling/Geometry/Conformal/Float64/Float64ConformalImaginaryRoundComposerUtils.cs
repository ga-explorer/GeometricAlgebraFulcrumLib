using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double radius, double[] position, double[] direction)
    {
        return ImaginaryRoundPointPair(
            radius,
            position.CreateLinVector(),
            direction.CreateLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double radius, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double radius, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double radius, LinFloat64Vector position, LinFloat64Vector direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double radius, RealVector position, RealVector direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(double[] point1, double[] point2)
    {
        return ImaginaryRoundPointPairFromPoints(
            point1.CreateLinVector(),
            point2.CreateLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            1,
            -radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            1,
            -radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            1,
            -radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(EuclideanSubspace point1, EuclideanSubspace point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).MagnitudeSquared();

        return new Float64ConformalRound(
            this,
            1,
            -radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double weight, double radius, double[] position, double[] direction)
    {
        return ImaginaryRoundPointPair(
            weight, 
            radius,
            position.CreateLinVector(),
            direction.CreateLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double weight, double radius, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double weight, double radius, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double weight, double radius, LinFloat64Vector position, LinFloat64Vector direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPair(double weight, double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(double weight, double[] point1, double[] point2)
    {
        return ImaginaryRoundPointPairFromPoints(
            weight, 
            point1.CreateLinVector(),
            point2.CreateLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(double weight, LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            weight,
            -radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            weight,
            -radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(double weight, LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            weight,
            -radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundPointPairFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).MagnitudeSquared();

        return new Float64ConformalRound(
            this,
            weight,
            -radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircle(double radius, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircle(double radius, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircle(double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircle(double weight, double radius, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircle(double weight, double radius, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircle(double weight, double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(double[] point1, double[] point2, double[] point3)
    {
        return ImaginaryRoundCircleFromPoints(
            point1.ToLinVector(), 
            point2.ToLinVector(), 
            point3.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = 1;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = 1;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(LinFloat64Vector point1, LinFloat64Vector point2, LinFloat64Vector point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        ).DecodeOpnsRound.Round();

        round.Weight = 1;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1.ToVector(),
            point2.ToVector(),
            point3.ToVector()
        ).DecodeOpnsRound.Round();

        round.Weight = 1;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(double weight, double[] point1, double[] point2, double[] point3)
    {
        return ImaginaryRoundCircleFromPoints(
            weight,
            point1.ToLinVector(), 
            point2.ToLinVector(), 
            point3.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(double weight, LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = weight;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = weight;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(double weight, LinFloat64Vector point1, LinFloat64Vector point2, LinFloat64Vector point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        ).DecodeOpnsRound.Round();

        round.Weight = weight;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundCircleFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1.ToVector(),
            point2.ToVector(),
            point3.ToVector()
        ).DecodeOpnsRound.Round();

        round.Weight = weight;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphere3D(double radius, double[] position)
    {
        return ImaginaryRoundSphere(radius, position.ToLinVector3D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphere(double radius, LinFloat64Vector3D position)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphere(double radius, LinFloat64Vector3D position, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphere3D(double weight, double radius, double[] position)
    {
        return ImaginaryRoundSphere(weight, radius, position.ToLinVector3D());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphere(double weight, double radius, LinFloat64Vector3D position)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphere(double weight, double radius, LinFloat64Vector3D position, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphereFromPoints(double[] point1, double[] point2, double[] point3, double[] point4)
    {
        return ImaginaryRoundSphereFromPoints(
            EuclideanSpaceBase.Vector(point1),
            EuclideanSpaceBase.Vector(point2),
            EuclideanSpaceBase.Vector(point3),
            EuclideanSpaceBase.Vector(point4)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphereFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3, LinFloat64Vector3D point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1,
            point2,
            point3,
            point4
        ).DecodeOpnsRound.Round();

        round.Weight = 1;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphereFromPoints(EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3, EuclideanSubspace point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1.ToVector(),
            point2.ToVector(),
            point3.ToVector(),
            point4.ToVector()
        ).DecodeOpnsRound.Round();

        round.Weight = 1;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphereFromPoints(double weight, double[] point1, double[] point2, double[] point3, double[] point4)
    {
        return ImaginaryRoundSphereFromPoints(
            weight,
            EuclideanSpaceBase.Vector(point1),
            EuclideanSpaceBase.Vector(point2),
            EuclideanSpaceBase.Vector(point3),
            EuclideanSpaceBase.Vector(point4)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphereFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3, LinFloat64Vector3D point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1,
            point2,
            point3,
            point4
        ).DecodeOpnsRound.Round();

        round.Weight = weight;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundSphereFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3, EuclideanSubspace point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1.ToVector(),
            point2.ToVector(),
            point3.ToVector(),
            point4.ToVector()
        ).DecodeOpnsRound.Round();

        round.Weight = weight;
        round.RadiusSquared = -round.RadiusSquared;

        return round;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRound(double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRound(double radius, Float64ConformalBlade position, Float64ConformalBlade direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            -radius * radius,
            position,
            direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRound(double weight, double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRound(double weight, double radius, Float64ConformalBlade position, Float64ConformalBlade direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            -radius * radius,
            position,
            direction
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromColumnVectors(double radius, LinFloat64Vector2D position, double[,] directionVectors)
    {
        var direction = 
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors);

        return ImaginaryRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double radius, LinFloat64Vector2D position, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return ImaginaryRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double radius, LinFloat64Vector3D position, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return ImaginaryRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double radius, LinFloat64Vector position, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return ImaginaryRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double radius, EuclideanSubspace position, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return ImaginaryRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double radius, EuclideanSubspace position, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return ImaginaryRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromColumnVectors(double weight, double radius, LinFloat64Vector2D position, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors);

        return ImaginaryRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double weight, double radius, LinFloat64Vector2D position, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return ImaginaryRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double weight, double radius, LinFloat64Vector3D position, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return ImaginaryRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double weight, double radius, LinFloat64Vector position, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return ImaginaryRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double weight, double radius, EuclideanSubspace position, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return ImaginaryRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound ImaginaryRoundFromVectors(double weight, double radius, EuclideanSubspace position, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return ImaginaryRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }


}