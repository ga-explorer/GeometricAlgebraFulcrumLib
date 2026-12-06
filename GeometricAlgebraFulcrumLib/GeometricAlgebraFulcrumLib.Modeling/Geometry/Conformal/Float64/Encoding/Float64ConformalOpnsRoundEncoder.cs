using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public class Float64ConformalOpnsRoundEncoder :
    Float64ConformalEncoderBase
{
    internal Float64ConformalOpnsRoundEncoder(Float64ConformalSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY)
    {
        return GeometricSpace.Encode.IpnsRound.Point(pointX, pointY).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY, double pointZ)
    {
        return GeometricSpace.Encode.IpnsRound.Point(pointX, pointY, pointZ).CGaUnDual();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(params double[] point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector2D point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector3D point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(RealVector point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PointPair(double[] point1, double[] point2)
    {
        return RoundFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PointPair(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        return RoundFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PointPair(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        return RoundFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PointPair(RealVector point1, RealVector point2)
    {
        return RoundFromPoints(
            point1,
            point2
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle(double[] point1, double[] point2, double[] point3)
    {
        return RoundFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        return RoundFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        return RoundFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle(RealVector point1, RealVector point2, RealVector point3)
    {
        return RoundFromPoints(
            point1,
            point2,
            point3
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle(EuclideanSubspace point1, EuclideanSubspace point2, EuclideanSubspace point3)
    {
        return RoundFromPoints(
            point1.ToVector(),
            point2.ToVector(),
            point3.ToVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Sphere(double[] point1, double[] point2, double[] point3, double[] point4)
    {
        return RoundFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector(),
            point4.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Sphere(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3, LinFloat64Vector3D point4)
    {
        return RoundFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector(),
            point4.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Sphere(RealVector point1, RealVector point2, RealVector point3, RealVector point4)
    {
        return RoundFromPoints(
            point1,
            point2,
            point3,
            point4
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RoundFromPoint(RealVector point)
    {
        return GeometricSpace.Encode.IpnsRound.Point(point).CGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RoundFromPoints(RealVector point1, RealVector point2)
    {
        GeometricSpace.ValidateIs4DOrMore();

        var p1 = GeometricSpace.Encode.IpnsRound.Point(point1);
        var p2 = GeometricSpace.Encode.IpnsRound.Point(point2);

        return p1.Op(p2);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RoundFromPoints(RealVector point1, RealVector point2, RealVector point3)
    {
        GeometricSpace.ValidateIs4DOrMore();

        var p1 = GeometricSpace.Encode.IpnsRound.Point(point1);
        var p2 = GeometricSpace.Encode.IpnsRound.Point(point2);
        var p3 = GeometricSpace.Encode.IpnsRound.Point(point3);

        return p1.Op(p2).Op(p3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RoundFromPoints(RealVector point1, RealVector point2, RealVector point3, RealVector point4)
    {
        GeometricSpace.ValidateIs5DOrMore();

        var p1 = GeometricSpace.Encode.IpnsRound.Point(point1);
        var p2 = GeometricSpace.Encode.IpnsRound.Point(point2);
        var p3 = GeometricSpace.Encode.IpnsRound.Point(point3);
        var p4 = GeometricSpace.Encode.IpnsRound.Point(point4);

        return p1.Op(p2).Op(p3).Op(p4);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RoundFromRowPoints(double[,] pointList)
    {
        var points = 
            pointList
                .RowsToMathNetVectors()
                .Select(GeometricSpace.Encode.IpnsRound.PointAsVector);

        return new Float64ConformalBlade(
            GeometricSpace, 
            MinkowskiSpaceBase.Subspace(points)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RoundFromColumnPoints(double[,] pointList)
    {
        var points =
            pointList
                .ColumnsToMathNetVectors()
                .Select(GeometricSpace.Encode.IpnsRound.PointAsVector);

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSpaceBase.Subspace(points)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RoundFromPoints(params RealVector[] pointArray)
    {
        var points =
            pointArray.Select(GeometricSpace.Encode.IpnsRound.PointAsVector);

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSpaceBase.Subspace(points)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RoundFromPoints(IEnumerable<RealVector> pointList)
    {
        var points =
            pointList.Select(GeometricSpace.Encode.IpnsRound.PointAsVector);

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSpaceBase.Subspace(points)
        );
    }
}