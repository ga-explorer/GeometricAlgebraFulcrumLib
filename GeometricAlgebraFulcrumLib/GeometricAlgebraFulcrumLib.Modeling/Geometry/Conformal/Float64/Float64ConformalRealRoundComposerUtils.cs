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
    public Float64ConformalRound RealRoundPointPair(double radius, double[] position, double[] direction)
    {
        return RealRoundPointPair(
            radius,
            position.ToLinVector(),
            direction.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double radius, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double radius, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double radius, LinFloat64Vector position, LinFloat64Vector direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double radius, RealVector position, RealVector direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double weight, double radius, double[] position, double[] direction)
    {
        return RealRoundPointPair(
            weight, 
            radius,
            position.ToLinVector(),
            direction.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double weight, double radius, LinFloat64Vector2D position, LinFloat64Vector2D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double weight, double radius, LinFloat64Vector3D position, LinFloat64Vector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double weight, double radius, LinFloat64Vector position, LinFloat64Vector direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPair(double weight, double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Vector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(double[] point1, double[] point2)
    {
        return RealRoundPointPairFromPoints(
            point1.ToLinVector(),
            point2.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(EuclideanSubspace point1, EuclideanSubspace point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).MagnitudeSquared();

        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(double weight, double[] point1, double[] point2)
    {
        return RealRoundPointPairFromPoints(
            weight, 
            point1.ToLinVector(),
            point2.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(double weight, LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(double weight, LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).L2NormSquared();

        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundPointPairFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2)
    {
        var center = (point1 + point2) / 2;
        var direction = point2 - point1;
        var radiusSquared = (point1 - center).MagnitudeSquared();

        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle2D(double radius, double positionX, double positionY)
    {
        return RealRoundCircle(
            radius,
            LinFloat64Vector2D.Create(positionX, positionY)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle2D(double radius, double[] position)
    {
        return RealRoundCircle(
            radius,
            position.ToLinVector2D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle(double radius, LinFloat64Vector2D position)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(LinFloat64Bivector2D.E12)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle(double radius, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle(double radius, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle(double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle2D(double weight, double radius, double positionX, double positionY)
    {
        return RealRoundCircle(
            weight,
            radius,
            LinFloat64Vector2D.Create(positionX, positionY)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle2D(double weight, double radius, double[] position)
    {
        return RealRoundCircle(
            weight,
            radius,
            position.ToLinVector2D()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle(double weight, double radius, LinFloat64Vector2D position)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(LinFloat64Bivector2D.E12)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle(double weight, double radius, LinFloat64Vector2D position, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle(double weight, double radius, LinFloat64Vector3D position, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircle(double weight, double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(double[] point1, double[] point2, double[] point3)
    {
        return RealRoundCircleFromPoints(
            point1.ToLinVector(),
            point2.ToLinVector(),
            point3.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = 1;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = 1;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(LinFloat64Vector point1, LinFloat64Vector point2, LinFloat64Vector point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        ).DecodeOpnsRound.Round();

        round.Weight = 1;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = 1;

        return round;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(double weight, double[] point1, double[] point2, double[] point3)
    {
        return RealRoundCircleFromPoints(
            weight, 
            point1.ToLinVector(),
            point2.ToLinVector(),
            point3.ToLinVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(double weight, LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = weight;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = weight;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(double weight, LinFloat64Vector point1, LinFloat64Vector point2, LinFloat64Vector point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        ).DecodeOpnsRound.Round();

        round.Weight = weight;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundCircleFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        var round = Encode.OpnsRound.Circle(
            point1,
            point2,
            point3
        ).DecodeOpnsRound.Round();

        round.Weight = weight;

        return round;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphere3D(double radius, double[] position)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(1)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphere(double radius, double positionX, double positionY, double positionZ)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(positionX, positionY, positionZ),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphere(double radius, LinFloat64Vector3D position)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphere(double radius, LinFloat64Vector3D position, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphere3D(double weight, double radius, double[] position)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(1)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphere(double weight, double radius, double positionX, double positionY, double positionZ)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(positionX, positionY, positionZ),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphere(double weight, double radius, LinFloat64Vector3D position)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphere(double weight, double radius, LinFloat64Vector3D position, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Trivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphereFromPoints(double[] point1, double[] point2, double[] point3, double[] point4)
    {
        return RealRoundSphereFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector(),
            point4.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphereFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3, LinFloat64Vector3D point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1,
            point2,
            point3,
            point4
        ).DecodeOpnsRound.Round();

        round.Weight = 1;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphereFromPoints(RealVector point1, RealVector point2, RealVector point3, RealVector point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1,
            point2,
            point3,
            point4
        ).DecodeOpnsRound.Round();

        round.Weight = 1;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphereFromPoints(EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3, EuclideanSubspace point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1.ToVector(),
            point2.ToVector(),
            point3.ToVector(),
            point4.ToVector()
        ).DecodeOpnsRound.Round();

        round.Weight = 1;

        return round;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphereFromPoints(double weight, double[] point1, double[] point2, double[] point3, double[] point4)
    {
        return RealRoundSphereFromPoints(
            weight,
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector(),
            point4.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphereFromPoints(double weight, LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3, LinFloat64Vector3D point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1,
            point2,
            point3,
            point4
        ).DecodeOpnsRound.Round();

        round.Weight = weight;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphereFromPoints(double weight, RealVector point1, RealVector point2, RealVector point3, RealVector point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1,
            point2,
            point3,
            point4
        ).DecodeOpnsRound.Round();

        round.Weight = weight;

        return round;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundSphereFromPoints(double weight, EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3, EuclideanSubspace point4)
    {
        var round = Encode.OpnsRound.Sphere(
            point1.ToVector(),
            point2.ToVector(),
            point3.ToVector(),
            point4.ToVector()
        ).DecodeOpnsRound.Round();

        round.Weight = weight;

        return round;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRound(double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRound(double radius, Float64ConformalBlade position, Float64ConformalBlade direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radius * radius,
            position,
            direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRound(double weight, double radius, EuclideanSubspace position, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRound(double weight, double radius, Float64ConformalBlade position, Float64ConformalBlade direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radius * radius,
            position,
            direction
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromRowVectors(double radius, double[] position, double[,] directionVectors)
    {
        var direction = 
            EuclideanSpaceBase.SubspaceFromRows(directionVectors);

        return RealRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromColumnVectors(double radius, double[] position, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors);

        return RealRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double radius, LinFloat64Vector2D position, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return RealRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double radius, LinFloat64Vector3D position, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return RealRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double radius, LinFloat64Vector position, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return RealRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double radius, EuclideanSubspace position, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return RealRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double radius, EuclideanSubspace position, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return RealRound(
            1,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromRowVectors(double weight, double radius, double[] position, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromRows(directionVectors);

        return RealRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromColumnVectors(double weight, double radius, double[] position, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors);

        return RealRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double weight, double radius, LinFloat64Vector2D position, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return RealRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double weight, double radius, LinFloat64Vector3D position, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return RealRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double weight, double radius, LinFloat64Vector position, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return RealRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double weight, double radius, EuclideanSubspace position, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return RealRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RealRoundFromVectors(double weight, double radius, EuclideanSubspace position, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return RealRound(
            weight,
            radius,
            Encode.VGa.Vector(position),
            Encode.VGa.Blade(direction)
        );
    }

}