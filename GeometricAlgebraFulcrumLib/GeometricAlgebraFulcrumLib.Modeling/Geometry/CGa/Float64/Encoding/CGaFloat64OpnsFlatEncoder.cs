using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Blades;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using System.Diagnostics;
using System.Runtime.CompilerServices;


namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Encoding;

public class CGaFloat64OpnsFlatEncoder :
    CGaFloat64EncoderBase
{
    internal CGaFloat64OpnsFlatEncoder(CGaFloat64GeometricSpace geometricSpace) 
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
    public CGaFloat64Blade Point(double pointX, double pointY)
    {
        return Point(
            LinFloat64Vector2D.Create(pointX, pointY).ToXGaVector()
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
    public CGaFloat64Blade Point(double pointX, double pointY, double pointZ)
    {
        return Point(
            LinFloat64Vector3D.Create(pointX, pointY, pointZ).ToXGaVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(params double[] point)
    {
        return Point(
            point.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a 2D Euclidean point into a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector2D point)
    {
        return Point(
            point.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a 3D Euclidean point into a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector3D point)
    {
        return Point(
            point.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector point)
    {
        return Point(
            point.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(XGaFloat64Vector point)
    {
        return GeometricSpace.Eoi.TranslateBy(point);
    }

    /// <summary>
    /// Convert a Euclidean point a CGA OPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(CGaFloat64Blade point)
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
    public CGaFloat64Blade Line2D(double distance, double normalX, double normalY)
    {
        GeometricSpace.ValidateIs4D();

        return HyperPlane(
            distance,
            GeometricSpace.EuclideanProcessor.Vector(normalX, normalY)
        );
    }
    
    /// <summary>
    /// Convert a 2D normal vector and distance to origin into a CGA OPNS flat line
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line2D(double distance, double[] normal)
    {
        GeometricSpace.ValidateIs4D();
        normal.ValidateLength(2);

        return HyperPlane(
            distance,
            GeometricSpace.EuclideanProcessor.Vector(normal[0], normal[1])
        );
    }

    /// <summary>
    /// Convert a 2D normal vector and distance to origin into a CGA OPNS flat line
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line2D(double distance, LinFloat64Vector2D normal)
    {
        GeometricSpace.ValidateIs4D();

        return HyperPlane(
            distance,
            normal.ToXGaVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and a direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(double[] point, double[] vector)
    {
        return Line(
            point.ToXGaVector(),
            vector.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and a direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(LinFloat64Vector2D point, LinFloat64Vector2D vector)
    {
        return Line(
            point.ToXGaVector(),
            vector.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and a direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(LinFloat64Vector3D point, LinFloat64Vector3D vector)
    {
        return Line(
            point.ToXGaVector(),
            vector.ToXGaVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and a direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(LinFloat64Vector point, LinFloat64Vector vector)
    {
        return Line(
            point.ToXGaVector(),
            vector.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and direction vector into a CGA OPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(XGaFloat64Vector point, XGaFloat64Vector direction)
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
    public CGaFloat64Blade Line(CGaFloat64Blade point, CGaFloat64Blade direction)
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
    public CGaFloat64Blade LineFromPoints(double[] point1, double[] point2)
    {
        return LineFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert two Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        return LineFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert two Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        return LineFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }
    
    /// <summary>
    /// Convert two Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        return LineFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a set of 2 Euclidean points into a CGA OPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(XGaFloat64Vector point1, XGaFloat64Vector point2)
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
    public CGaFloat64Blade Plane3D(double[] point, double[] normal)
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
    public CGaFloat64Blade Plane3D(LinFloat64Vector3D point, LinFloat64Vector3D normal)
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
    public CGaFloat64Blade Plane3D(double distance, double[] normal)
    {
        GeometricSpace.ValidateIs5D();
        normal.ValidateLength(3); 

        return HyperPlane(
            distance,
            GeometricSpace.EuclideanProcessor.Vector(normal)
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
    public CGaFloat64Blade Plane3D(double distance, double normalX, double normalY, double normalZ)
    {
        GeometricSpace.ValidateIs5D();

        return HyperPlane(
            distance,
            GeometricSpace.EuclideanProcessor.Vector(normalX, normalY, normalZ)
        );
    }

    /// <summary>
    /// Convert a 3D normal vector and distance to origin into a CGA OPNS flat plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Plane3D(double distance, LinFloat64Vector3D normal)
    {
        GeometricSpace.ValidateIs5D();

        return HyperPlane(
            distance,
            normal.ToXGaVector()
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
    public CGaFloat64Blade Plane(double[] point, double[] vector1, double[] vector2)
    {
        return Plane(
            point.ToXGaVector(),
            vector1.ToXGaVector(),
            vector2.ToXGaVector()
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
    public CGaFloat64Blade Plane(LinFloat64Vector2D point, LinFloat64Vector2D vector1, LinFloat64Vector2D vector2)
    {
        return Plane(
            point.ToXGaVector(),
            vector1.ToXGaVector(),
            vector2.ToXGaVector()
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
    public CGaFloat64Blade Plane(LinFloat64Vector3D point, LinFloat64Vector3D vector1, LinFloat64Vector3D vector2)
    {
        return Plane(
            point.ToXGaVector(),
            vector1.ToXGaVector(),
            vector2.ToXGaVector()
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
    public CGaFloat64Blade Plane(LinFloat64Vector point, LinFloat64Vector vector1, LinFloat64Vector vector2)
    {
        return Plane(
            point.ToXGaVector(),
            vector1.ToXGaVector(),
            vector2.ToXGaVector()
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
    public CGaFloat64Blade Plane(XGaFloat64Vector point, XGaFloat64Vector vector1, XGaFloat64Vector vector2)
    {
        return Plane(
            point,
            vector1.Op(vector2)
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="egaBivector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Plane(LinFloat64Vector2D point, LinFloat64Bivector2D egaBivector)
    {
        return Plane(
            point.ToXGaVector(),
            egaBivector.ToXGaBivector()
        );
    }

    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="egaBivector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Plane(LinFloat64Vector3D point, LinFloat64Bivector3D egaBivector)
    {
        return Plane(
            point.ToXGaVector(),
            egaBivector.ToXGaBivector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA OPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Plane(XGaFloat64Vector point, XGaFloat64Bivector direction)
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
    public CGaFloat64Blade PlaneFromPoints(double[] point1, double[] point2, double[] point3)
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
    public CGaFloat64Blade PlaneFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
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
    public CGaFloat64Blade PlaneFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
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
    public CGaFloat64Blade PlaneFromPoints(LinFloat64Vector point1, LinFloat64Vector point2, LinFloat64Vector point3)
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
    public CGaFloat64Blade PlaneFromPoints(XGaFloat64Vector point1, XGaFloat64Vector point2, XGaFloat64Vector point3)
    {
        var direction =
            (point2 - point1).Op(point3 - point1);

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
    public CGaFloat64Blade HyperPlane(double distance, double[] normal)
    {
        return HyperPlane(
            distance, 
            normal.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, LinFloat64Vector2D normal)
    {
        return HyperPlane(
            distance, 
            normal.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, LinFloat64Vector3D normal)
    {
        return HyperPlane(
            distance, 
            normal.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, LinFloat64Vector normal)
    {
        return HyperPlane(
            distance, 
            normal.ToXGaVector()
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA OPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, XGaFloat64Vector normal)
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
    public CGaFloat64Blade HyperPlane(double distance, CGaFloat64Blade normal)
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
    public CGaFloat64Blade Flat(XGaFloat64Vector point, XGaFloat64KVector direction)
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
    public CGaFloat64Blade FlatFromRowPoints(double[,] pointArray)
    {
        return FlatFromPoints(
            pointArray.RowsToXGaVectors().ToArray()
        );
    }
    
    /// <summary>
    /// Convert a set of Euclidean points into a CGA OPNS flat
    /// </summary>
    /// <param name="pointArray"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade FlatFromColumnPoints(double[,] pointArray)
    {
        return FlatFromPoints(
            pointArray.ColumnsToXGaVectors().ToArray()
        );
    }

    /// <summary>
    /// Convert a set of Euclidean points into a CGA OPNS flat
    /// </summary>
    /// <param name="pointArray"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade FlatFromPoints(params XGaFloat64Vector[] pointArray)
    {
        var point1 =
            pointArray[0];

        var direction =
            pointArray
                .Skip(1)
                .Select(point2 => point2 - point1)
                .Op(GeometricSpace.Processor);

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
    public CGaFloat64Blade FlatFromPoints(IReadOnlyList<XGaFloat64Vector> pointList)
    {
        var point1 =
            pointList[0];

        var direction =
            pointList
                .Skip(1)
                .Select(point2 => point2 - point1)
                .Op(GeometricSpace.Processor);

        return Flat(
            point1,
            direction
        );
    }

}