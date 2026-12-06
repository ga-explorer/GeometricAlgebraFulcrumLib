using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public class Float64ConformalOpnsFlatEncoder :
    Float64ConformalEncoderBase
{
    internal Float64ConformalOpnsFlatEncoder(Float64ConformalSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    /// <summary>
    /// Convert a 2D Euclidean point into a CGA OPNS flat point
    /// </summary>
    /// <param name="pointX"></param>
    /// <param name="pointY"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY)
    {
        return Point(
            LinFloat64Vector2D.Create(pointX, pointY).ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a 3D Euclidean point into a CGA OPNS flat point
    /// </summary>
    /// <param name="pointX"></param>
    /// <param name="pointY"></param>
    /// <param name="pointZ"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY, double pointZ)
    {
        return Point(
            LinFloat64Vector3D.Create(pointX, pointY, pointZ).ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(params double[] point)
    {
        return Point(
            point.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a 2D Euclidean point into a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector2D point)
    {
        return Point(
            point.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a 3D Euclidean point into a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector3D point)
    {
        return Point(
            point.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector point)
    {
        return Point(
            point.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(RealVector point)
    {
        return GeometricSpace.Eoi.TranslateBy(point);
    }

    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(EuclideanSubspace point)
    {
        return GeometricSpace.Eoi.TranslateBy(point);
    }

    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(Float64ConformalBlade point)
    {
        return GeometricSpace.Eoi.TranslateBy(point);
    }

    
    /// <summary>
    /// Convert a 2D normal vector and distance to origin into a CGA OPNS flat line
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normalX"></param>
    /// <param name="normalY"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line2D(double distance, double normalX, double normalY)
    {
        GeometricSpace.ValidateIs4D();

        return HyperPlane(
            distance,
            GeometricSpace.EuclideanSpaceBase.Vector(normalX, normalY)
        );
    }
    
    /// <summary>
    /// Convert a 2D normal vector and distance to origin into a CGA OPNS flat line
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line2D(double distance, double[] normal)
    {
        GeometricSpace.ValidateIs4D();
        normal.ValidateLength(2);

        return HyperPlane(
            distance,
            GeometricSpace.EuclideanSpaceBase.Vector(normal[0], normal[1])
        );
    }

    /// <summary>
    /// Convert a 2D normal vector and distance to origin into a CGA OPNS flat line
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line2D(double distance, LinFloat64Vector2D normal)
    {
        GeometricSpace.ValidateIs4D();

        return HyperPlane(
            distance,
            normal.ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and a direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(double[] point, double[] vector)
    {
        return Line(
            point.ToMathNetVector(),
            vector.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and a direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(LinFloat64Vector2D point, LinFloat64Vector2D vector)
    {
        return Line(
            point.ToMathNetVector(),
            vector.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and a direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(LinFloat64Vector3D point, LinFloat64Vector3D vector)
    {
        return Line(
            point.ToMathNetVector(),
            vector.ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and a direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(LinFloat64Vector point, LinFloat64Vector vector)
    {
        return Line(
            point.ToMathNetVector(),
            vector.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(RealVector point, RealVector direction)
    {
        var directionOpEi =
            direction
                .EncodeVGaVector(GeometricSpace)
                .DivideByNorm()
                .Op(GeometricSpace.Ei);

        return GeometricSpace.Eo.Op(directionOpEi).TranslateBy(point);
    }

    /// <summary>
    /// Convert a Euclidean point and direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(Float64ConformalBlade point, Float64ConformalBlade direction)
    {
        Debug.Assert(
            point.IsVGaVector() &&
            direction.IsVGaVector()
        );

        var directionOpEi =
            direction
                .DivideByNorm()
                .Op(GeometricSpace.Ei);

        return GeometricSpace.Eo.Op(directionOpEi).TranslateBy(point);
    }

    
    /// <summary>
    /// Convert two Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(double[] point1, double[] point2)
    {
        return LineFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert two Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        return LineFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert two Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        return LineFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert two Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        return LineFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a set of 2 Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(RealVector point1, RealVector point2)
    {
        return Line(
            point1,
            point2 - point1
        );
    }

    
    /// <summary>
    /// Convert a 3D Euclidean point and normal vector into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane3D(double[] point, double[] normal)
    {
        GeometricSpace.ValidateIs5D();

        return Plane3D(
            LinFloat64Vector3D.Create(point),
            LinFloat64Vector3D.Create(normal)
        );
    }

    /// <summary>
    /// Convert a 3D Euclidean point and normal vector into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane3D(LinFloat64Vector3D point, LinFloat64Vector3D normal)
    {
        GeometricSpace.ValidateIs5D();

        var directionBivector =
            normal.NormalToDirection3D();

        return Plane(
            point,
            directionBivector
        );
    }

    /// <summary>
    /// Convert a 3D normal vector and distance to origin into a CGA OPNS flat plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane3D(double distance, double[] normal)
    {
        GeometricSpace.ValidateIs5D();
        normal.ValidateLength(3); 

        return HyperPlane(
            distance,
            GeometricSpace.EuclideanSpaceBase.Vector(normal)
        );
    }

    /// <summary>
    /// Convert a 3D normal vector and distance to origin into a CGA OPNS flat plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normalX"></param>
    /// <param name="normalY"></param>
    /// <param name="normalZ"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane3D(double distance, double normalX, double normalY, double normalZ)
    {
        GeometricSpace.ValidateIs5D();

        return HyperPlane(
            distance,
            GeometricSpace.EuclideanSpaceBase.Vector(normalX, normalY, normalZ)
        );
    }

    /// <summary>
    /// Convert a 3D normal vector and distance to origin into a CGA OPNS flat plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane3D(double distance, LinFloat64Vector3D normal)
    {
        GeometricSpace.ValidateIs5D();

        return HyperPlane(
            distance,
            normal.ToMathNetVector()
        );
    }
    

    /// <summary>
    /// Convert a Euclidean point and two direction vectors into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector1"></param>
    /// <param name="vector2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(double[] point, double[] vector1, double[] vector2)
    {
        return Plane(
            point.ToMathNetVector(),
            vector1.ToMathNetVector(),
            vector2.ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and two direction vectors into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector1"></param>
    /// <param name="vector2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(LinFloat64Vector2D point, LinFloat64Vector2D vector1, LinFloat64Vector2D vector2)
    {
        return Plane(
            point.ToMathNetVector(),
            vector1.ToMathNetVector(),
            vector2.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and two direction vectors into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector1"></param>
    /// <param name="vector2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(LinFloat64Vector3D point, LinFloat64Vector3D vector1, LinFloat64Vector3D vector2)
    {
        return Plane(
            point.ToMathNetVector(),
            vector1.ToMathNetVector(),
            vector2.ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and two direction vectors into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector1"></param>
    /// <param name="vector2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(LinFloat64Vector point, LinFloat64Vector vector1, LinFloat64Vector vector2)
    {
        return Plane(
            point.ToMathNetVector(),
            vector1.ToMathNetVector(),
            vector2.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and two direction vectors into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector1"></param>
    /// <param name="vector2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(RealVector point, RealVector vector1, RealVector vector2)
    {
        return Plane(
            point,
            EuclideanSpaceBase.BivectorSubspace(vector1, vector2)
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="egaBivector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(LinFloat64Vector2D point, LinFloat64Bivector2D egaBivector)
    {
        return Plane(
            point.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace2D(egaBivector)
        );
    }

    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="egaBivector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(LinFloat64Vector3D point, LinFloat64Bivector3D egaBivector)
    {
        return Plane(
            point.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(egaBivector)
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(RealVector point, EuclideanSubspace direction)
    {
        var directionOpEi =
            direction
                .EncodeVGaBivector(GeometricSpace)
                .DivideByNorm()
                .Op(GeometricSpace.Ei);

        return GeometricSpace.Eo.Op(directionOpEi).TranslateBy(point);
    }

    
    /// <summary>
    /// Convert a set of 3 Euclidean points into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <param name="point3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(double[] point1, double[] point2, double[] point3)
    {
        return Plane(
            point1,
            point2.VectorSubtract(point1),
            point3.VectorSubtract(point1)
        );
    }

    /// <summary>
    /// Convert a set of 3 Euclidean points into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <param name="point3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        return Plane(
            point1,
            point2 - point1,
            point3 - point1
        );
    }

    /// <summary>
    /// Convert a set of 3 Euclidean points into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <param name="point3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        return Plane(
            point1,
            point2 - point1,
            point3 - point1
        );
    }
    
    /// <summary>
    /// Convert a set of 3 Euclidean points into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <param name="point3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(LinFloat64Vector point1, LinFloat64Vector point2, LinFloat64Vector point3)
    {
        return Plane(
            point1,
            point2 - point1,
            point3 - point1
        );
    }

    /// <summary>
    /// Convert a set of 3 Euclidean points into a CGA OPNS flat
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <param name="point3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(RealVector point1, RealVector point2, RealVector point3)
    {
        var direction =
            EuclideanSpaceBase.BivectorSubspace(
                point2 - point1, 
                point3 - point1
            );

        return Plane(
            point1,
            direction
        );
    }

    
    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, double[] normal)
    {
        return HyperPlane(
            distance, 
            normal.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, LinFloat64Vector2D normal)
    {
        return HyperPlane(
            distance, 
            normal.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, LinFloat64Vector3D normal)
    {
        return HyperPlane(
            distance, 
            normal.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, LinFloat64Vector normal)
    {
        return HyperPlane(
            distance, 
            normal.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, RealVector normal)
    {
        return HyperPlane(
            distance, 
            normal.EncodeVGaVector(GeometricSpace)
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, EuclideanSubspace normal)
    {
        return HyperPlane(
            distance,
            normal.EncodeVGaBlade(GeometricSpace)
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, Float64ConformalBlade normal)
    {
        Debug.Assert(normal.IsVGaVector());

        return normal
            .DivideByNorm()
            .TranslateBy(normal.SetNorm(distance))
            .Negative()
            .IpnsToOpns();
    }


    /// <summary>
    /// Convert a Euclidean point and direction blade into a CGA OPNS flat
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Flat(RealVector point, EuclideanSubspace direction)
    {
        var directionOpEi =
            direction
                .EncodeVGaBlade(GeometricSpace)
                .DivideByNorm()
                .Op(GeometricSpace.Ei);

        return GeometricSpace.Eo.Op(directionOpEi).TranslateBy(point);
    }
    
    /// <summary>
    /// Convert a set of Euclidean points into a CGA OPNS flat
    /// </summary>
    /// <param name="pointArray"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade FlatFromRowPoints(double[,] pointArray)
    {
        return FlatFromPoints(
            pointArray.RowsToMathNetVectors().ToArray()
        );
    }
    
    /// <summary>
    /// Convert a set of Euclidean points into a CGA OPNS flat
    /// </summary>
    /// <param name="pointArray"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade FlatFromColumnPoints(double[,] pointArray)
    {
        return FlatFromPoints(
            pointArray.ColumnsToMathNetVectors().ToArray()
        );
    }

    /// <summary>
    /// Convert a set of Euclidean points into a CGA OPNS flat
    /// </summary>
    /// <param name="pointArray"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade FlatFromPoints(params RealVector[] pointArray)
    {
        var point1 =
            pointArray[0];

        var directionVectors = new RealVector[pointArray.Length - 1];

        for (var i = 0; i < pointArray.Length - 1; i++)
            directionVectors[i] = pointArray[i + 1] - pointArray[i];

        var direction = 
            EuclideanSpaceBase.Subspace(directionVectors);

        return Flat(
            point1,
            direction
        );
    }

    /// <summary>
    /// Convert a set of Euclidean points into a CGA OPNS flat
    /// </summary>
    /// <param name="pointList"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade FlatFromPoints(IReadOnlyList<RealVector> pointList)
    {
        var point1 =
            pointList[0];

        var directionVectors = new RealVector[pointList.Count - 1];

        for (var i = 0; i < pointList.Count - 1; i++)
            directionVectors[i] = pointList[i + 1] - pointList[i];

        var direction =
            EuclideanSpaceBase.Subspace(directionVectors);

        return Flat(
            point1,
            direction
        );
    }

}