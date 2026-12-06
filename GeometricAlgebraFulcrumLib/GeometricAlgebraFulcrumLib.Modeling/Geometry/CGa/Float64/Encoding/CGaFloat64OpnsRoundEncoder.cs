using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Blades;


namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Encoding;

public class CGaFloat64OpnsRoundEncoder :
    CGaFloat64EncoderBase
{
    internal CGaFloat64OpnsRoundEncoder(CGaFloat64GeometricSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(double pointX, double pointY)
    {
        return GeometricSpace.Encode.IpnsRound.Point(pointX, pointY).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(double pointX, double pointY, double pointZ)
    {
        return GeometricSpace.Encode.IpnsRound.Point(pointX, pointY, pointZ).CGaUnDual();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(params double[] point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector2D point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector3D point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(XGaFloat64Vector point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PointPair(double[] point1, double[] point2)
    {
        return RoundFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PointPair(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        return RoundFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PointPair(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        return RoundFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PointPair(XGaFloat64Vector point1, XGaFloat64Vector point2)
    {
        return RoundFromPoints(
            point1,
            point2
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle(double[] point1, double[] point2, double[] point3)
    {
        return RoundFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector(),
            point3.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        return RoundFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector(),
            point3.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        return RoundFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector(),
            point3.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle(XGaFloat64Vector point1, XGaFloat64Vector point2, XGaFloat64Vector point3)
    {
        return RoundFromPoints(
            point1,
            point2,
            point3
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Sphere(double[] point1, double[] point2, double[] point3, double[] point4)
    {
        return RoundFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector(),
            point3.ToXGaVector(),
            point4.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Sphere(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3, LinFloat64Vector3D point4)
    {
        return RoundFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector(),
            point3.ToXGaVector(),
            point4.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Sphere(XGaFloat64Vector point1, XGaFloat64Vector point2, XGaFloat64Vector point3, XGaFloat64Vector point4)
    {
        return RoundFromPoints(
            point1,
            point2,
            point3,
            point4
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RoundFromPoint(XGaFloat64Vector point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RoundFromPoints(XGaFloat64Vector point1, XGaFloat64Vector point2)
    {
        GeometricSpace.ValidateIs4DOrMore();

        var p1 = GeometricSpace.Encode.IpnsRound.Point(point1);
        var p2 = GeometricSpace.Encode.IpnsRound.Point(point2);

        return p1.Op(p2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RoundFromPoints(XGaFloat64Vector point1, XGaFloat64Vector point2, XGaFloat64Vector point3)
    {
        GeometricSpace.ValidateIs4DOrMore();

        var p1 = GeometricSpace.Encode.IpnsRound.Point(point1);
        var p2 = GeometricSpace.Encode.IpnsRound.Point(point2);
        var p3 = GeometricSpace.Encode.IpnsRound.Point(point3);

        return p1.Op(p2).Op(p3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RoundFromPoints(XGaFloat64Vector point1, XGaFloat64Vector point2, XGaFloat64Vector point3, XGaFloat64Vector point4)
    {
        GeometricSpace.ValidateIs5DOrMore();

        var p1 = GeometricSpace.Encode.IpnsRound.Point(point1);
        var p2 = GeometricSpace.Encode.IpnsRound.Point(point2);
        var p3 = GeometricSpace.Encode.IpnsRound.Point(point3);
        var p4 = GeometricSpace.Encode.IpnsRound.Point(point4);

        return p1.Op(p2).Op(p3).Op(p4);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RoundFromRowPoints(double[,] pointList)
    {
        return pointList.RowsToXGaVectors().Select(GeometricSpace.Encode.IpnsRound.Point).Op();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RoundFromColumnPoints(double[,] pointList)
    {
        return pointList.ColumnsToXGaVectors().Select(GeometricSpace.Encode.IpnsRound.Point).Op();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RoundFromPoints(params XGaFloat64Vector[] pointArray)
    {
        return pointArray.Select(GeometricSpace.Encode.IpnsRound.Point).Op();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RoundFromPoints(IEnumerable<XGaFloat64Vector> pointList)
    {
        return pointList.Select(GeometricSpace.Encode.IpnsRound.Point).Op();
    }
}