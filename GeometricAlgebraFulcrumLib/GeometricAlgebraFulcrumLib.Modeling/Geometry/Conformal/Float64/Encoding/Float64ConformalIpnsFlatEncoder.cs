using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public class Float64ConformalIpnsFlatEncoder :
    Float64ConformalEncoderBase
{
    internal Float64ConformalIpnsFlatEncoder(Float64ConformalSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    /// <summary>
    /// Convert a 2D Euclidean point into a CGA IPNS flat point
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
    /// Convert a 3D Euclidean point into a CGA IPNS flat point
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
    /// Convert a Euclidean point a CGA IPNS flat point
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
    /// Convert a 2D Euclidean point into a CGA IPNS flat point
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
    /// Convert a 3D Euclidean point into a CGA IPNS flat point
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
    /// Convert a Euclidean point a CGA IPNS flat point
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
    /// Convert a Euclidean point a CGA IPNS flat point
    /// </summary>
    /// <param name="point"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(RealVector point)
    {
        return GeometricSpace.IeInv
            .GradeInvolution()
            .TranslateBy(point);
    }


    /// <summary>
    /// Convert a 2D normal vector and distance to origin into a CGA IPNS flat line
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normalX"></param>
    /// <param name="normalY"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line2D(double distance, double normalX, double normalY)
    {
        return HyperPlane(
            distance,
            LinFloat64Vector2D.Create(normalX, normalY).ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert a 2D normal vector and distance to origin into a CGA IPNS flat line
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line2D(double distance, LinFloat64Vector2D normal)
    {
        return HyperPlane(
            distance,
            LinFloat64Vector2D.Create(normal).ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and vector into a CGA IPNS flat line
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
    /// Convert a Euclidean point and a direction vector into a CGA IPNS flat line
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
    /// Convert a Euclidean point and a direction vector into a CGA IPNS flat line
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
    /// Convert a Euclidean point and direction vector into a CGA IPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(LinFloat64Vector point, LinFloat64Vector direction)
    {
        return direction
            .EncodeVGaBlade(GeometricSpace)
            .DivideByNorm()
            .VGaDual()
            .GradeInvolution()
            .TranslateBy(point);
    }

    /// <summary>
    /// Convert a Euclidean point and direction vector into a CGA IPNS flat line
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(RealVector point, RealVector direction)
    {
        return direction
            .EncodeVGaVector(GeometricSpace)
            .DivideByNorm()
            .VGaDual()
            .GradeInvolution()
            .TranslateBy(point);
    }

    
    /// <summary>
    /// Convert two Euclidean points into a CGA IPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(double[] point1, double[] point2)
    {
        return Line(
            point1.ToMathNetVector(),
            point2.VectorSubtract(point1).ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert two 2D Euclidean points into a CGA IPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        return Line(
            point1.ToMathNetVector(),
            (point2 - point1).ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert two 3D Euclidean points in 3D into a CGA IPNS flat line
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
    /// Convert two Euclidean points into a CGA IPNS flat line
    /// </summary>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(RealVector point1, RealVector point2)
    {
        var direction =
            point2 - point1;

        return Line(
            point1,
            direction
        );
    }


    /// <summary>
    /// Convert a 3D normal vector and distance to origin into a CGA IPNS flat plane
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
            LinFloat64Vector3D.Create(normalX, normalY, normalZ).ToMathNetVector()
        );
    }
    
    /// <summary>
    /// Convert a 3D normal vector and distance to origin into a CGA IPNS flat plane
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
            normal.ToMathNetVector()
        );
    }

    /// <summary>
    /// Convert a 3D normal vector and distance to origin into a CGA IPNS flat plane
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
    /// Convert a 3D Euclidean point and normal vector into a CGA IPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane3D(double[] point, double[] normal)
    {
        GeometricSpace.ValidateIs5D();

        var directionBivector =
            LinFloat64Vector3D.Create(normal).NormalToDirection3D();

        return Plane(
            LinFloat64Vector3D.Create(point),
            directionBivector
        );
    }

    /// <summary>
    /// Convert a 3D Euclidean point and normal direction vector into a CGA IPNS flat plane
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
    /// Convert a Euclidean point and two direction vectors into a CGA IPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector1"></param>
    /// <param name="vector2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(double[] point, double[] vector1, double[] vector2)
    {
        var directionBivector =
            EuclideanSpaceBase.BivectorSubspace(vector1, vector2);
        
        return Plane(
            point.ToMathNetVector(),
            directionBivector
        );
    }

    /// <summary>
    /// Convert a Euclidean point and two direction vectors into a CGA IPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="vector1"></param>
    /// <param name="vector2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(LinFloat64Vector3D point, LinFloat64Vector3D vector1, LinFloat64Vector3D vector2)
    {
        var directionBivector =
            vector1.Op(vector2);

        return Plane(
            point,
            directionBivector
        );
    }
    
    /// <summary>
    /// Convert a Euclidean point and two direction vectors into a CGA IPNS flat plane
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
    /// Convert a Euclidean point and two direction vectors into a CGA IPNS flat plane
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
            GeometricSpace.EuclideanSpaceBase.BivectorSubspace(vector1, vector2)
        );
    }

    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA IPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(LinFloat64Vector2D point, LinFloat64Bivector2D direction)
    {
        return Plane(
            point.ToMathNetVector(),
            GeometricSpace.EuclideanSpaceBase.BivectorSubspace2D(direction)
        );
    }

    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA IPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(LinFloat64Vector3D point, LinFloat64Bivector3D direction)
    {
        return Plane(
            point.ToMathNetVector(),
            GeometricSpace.EuclideanSpaceBase.BivectorSubspace3D(direction)
        );
    }

    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA IPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Plane(RealVector point, EuclideanSubspace direction)
    {
        if (direction.Grade != 2)
            throw new InvalidOperationException();

        return direction
            .EncodeVGaBivector(GeometricSpace)
            .DivideByNorm()
            .VGaDual()
            .GradeInvolution()
            .TranslateBy(point);
    }

    
    /// <summary>
    /// Convert a set of 3 Euclidean points into a CGA IPNS flat plane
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
    /// Convert a set of 3 Euclidean points into a CGA IPNS flat plane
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
    /// Convert a set of 3 Euclidean points into a CGA IPNS flat plane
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
    /// Convert a set of 3 Euclidean points into a CGA IPNS flat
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
    /// Convert a 3D Euclidean point and normal direction scalar into a CGA IPNS flat volume
    /// </summary>
    /// <param name="point"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Volume3D(LinFloat64Vector3D point, double normal)
    {
        GeometricSpace.ValidateIs5D();

        var directionTrivector =
            LinFloat64Trivector3D.Create(1d / normal);

        return Volume3D(
            point,
            directionTrivector
        );
    }

    /// <summary>
    /// Convert a 3D Euclidean point and direction 3-blade into a CGA IPNS flat volume
    /// </summary>
    /// <param name="point"></param>
    /// <param name="egaTrivector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Volume3D(LinFloat64Vector3D point, LinFloat64Trivector3D egaTrivector)
    {
        GeometricSpace.ValidateIs5D();

        return Volume(
            point.ToMathNetVector(),
            EuclideanSpaceBase.Trivector3D(egaTrivector)
        );
    }

    /// <summary>
    /// Convert a Euclidean point and direction 2-blade into a CGA IPNS flat plane
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Volume(RealVector point, EuclideanSubspace direction)
    {
        return direction
            .EncodeVGaBlade(GeometricSpace)
            .DivideByNorm()
            .VGaDual()
            .GradeInvolution()
            .TranslateBy(point);
    }

    
    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA IPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, double[] normal)
    {
        return HyperPlane(
            distance, 
            normal.EncodeVGaVector(GeometricSpace)
        );
    }
    
    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA IPNS flat hyper-plane
    /// </summary>
    /// <param name="distance"></param>
    /// <param name="normal"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, LinFloat64Vector normal)
    {
        return HyperPlane(
            distance, 
            normal.EncodeVGaVector(GeometricSpace)
        );
    }

    /// <summary>
    /// Convert a normal vector and distance to origin into a CGA IPNS flat hyper-plane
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
    /// Convert a normal vector and distance to origin into a CGA IPNS flat hyper-plane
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
            .Negative();
    }


    /// <summary>
    /// Convert a Euclidean point and direction blade into a CGA IPNS flat
    /// </summary>
    /// <param name="point"></param>
    /// <param name="direction"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Flat(RealVector point, EuclideanSubspace direction)
    {
        return direction
            .EncodeVGaBlade(GeometricSpace)
            .DivideByNorm()
            .VGaDual()
            .GradeInvolution()
            .TranslateBy(point);
    }
    
    
    /// <summary>
    /// Convert a set of Euclidean points into a CGA IPNS flat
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
    /// Convert a set of Euclidean points into a CGA IPNS flat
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
    /// Convert a set of Euclidean points into a CGA IPNS flat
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
    /// Convert a set of Euclidean points into a CGA IPNS flat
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