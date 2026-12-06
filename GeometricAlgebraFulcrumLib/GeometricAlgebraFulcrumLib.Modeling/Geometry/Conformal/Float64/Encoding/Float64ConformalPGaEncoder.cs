using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Versors;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public class Float64ConformalPGaEncoder :
    Float64ConformalEncoderBase
{
    internal Float64ConformalPGaEncoder(Float64ConformalSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return Point(
            GeometricSpace.EuclideanSpaceBase.Vector(pointX, pointY)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY, double pointZ)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return Point(
            GeometricSpace.EuclideanSpaceBase.Vector(pointX, pointY, pointZ)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(params double[] point)
    {
        return Point(
            point.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector2D point)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return Point(
            point.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector3D point)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return Point(
            point.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector point)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= point.VSpaceDimensions);

        return Point(
            point.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(RealVector point)
    {
        var vgaPoint = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point);

        return (GeometricSpace.Eo + vgaPoint).PGaUnDual();
        //return (Ie + VGaDual(vgaPoint).Op(Eo)).GetKVectorPart(Ie.Grade);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(EuclideanSubspace point)
    {
        var vgaPoint =
            GeometricSpace.EncodeVGa.MinkowskiSubspace(point);

        return (GeometricSpace.Eo + vgaPoint).PGaUnDual();
        //return (Ie + VGaDual(vgaPoint).Op(Eo)).GetKVectorPart(Ie.Grade);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(double[] point, double[] direction)
    {
        return Line(
            point.ToMathNetVector(),
            direction.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(LinFloat64Vector2D point, LinFloat64Vector2D direction)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return Line(
            point.ToMathNetVector(),
            direction.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(LinFloat64Vector3D point, LinFloat64Vector3D direction)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return Line(
            point.ToMathNetVector(),
            direction.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(LinFloat64Vector point, LinFloat64Vector direction)
    {
        return Line(
            point.ToMathNetVector(),
            direction.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Line(RealVector point, RealVector direction)
    {
        var vgaPoint = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point);

        var vgaDirection = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(direction);

        var p1 = GeometricSpace.Eo + vgaPoint;
        var p2 = p1 + vgaDirection;

        return p1.Op(p2).PGaUnDual();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(double[] point1, double[] point2)
    {
        return LineFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return LineFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return LineFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        return LineFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade LineFromPoints(RealVector point1, RealVector point2)
    {
        var vgaPoint1 = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point1);

        var vgaPoint2 = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point2);

        var p1 = GeometricSpace.Eo + vgaPoint1;
        var p2 = GeometricSpace.Eo + vgaPoint2;

        return p1.Op(p2).PGaUnDual();
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(double[] point1, double[] point2, double[] point3)
    {
        return PlaneFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return PlaneFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return PlaneFromPoints(
            point1.ToMathNetVector(),
            point2.ToMathNetVector(),
            point3.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PlaneFromPoints(RealVector point1, RealVector point2, RealVector point3)
    {
        var vgaPoint1 = GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point1);
        var vgaPoint2 = GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point2);
        var vgaPoint3 = GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point3);

        var p1 = GeometricSpace.Eo + vgaPoint1;
        var p2 = GeometricSpace.Eo + vgaPoint2;
        var p3 = GeometricSpace.Eo + vgaPoint3;

        return p1.Op(p2).Op(p3).PGaUnDual();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidLine2D(double[] point1, double[] point2)
    {
        return NormalMidLine2D(
            LinFloat64Vector2D.Create(point1),
            LinFloat64Vector2D.Create(point2)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidLine2D(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        GeometricSpace.ValidateIs4D();

        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);

        //var vgaPoint1 = GeometricSpace.EncodeVGa.VectorAsXGaVector(point1);
        //var vgaPoint2 = GeometricSpace.EncodeVGa.VectorAsXGaVector(point2);

        //var p1Dual = GeometricSpace.Eo + vgaPoint1;
        //var p2Dual = GeometricSpace.Eo + vgaPoint2;

        //var pgaLine = p1Dual.Op(p2Dual).PGaUnDual();

        //var p1 = p1Dual.PGaUnDual();
        //var p2 = p2Dual.PGaUnDual();

        //return (p1 + p2).Gp(pgaLine).VectorPartToConformalBlade(GeometricSpace);
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidPlane3D(double[] point1, double[] point2)
    {
        GeometricSpace.ValidateIs5D();
        point1.ValidateLength(3); 
        point2.ValidateLength(3); 

        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2.VectorSubtract(point1);

        return HyperPlane(distance, normal);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidPlane3D(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        GeometricSpace.ValidateIs5D();

        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);

        //var vgaPoint1 = GeometricSpace.EncodeVGa.VectorAsXGaVector(point1);
        //var vgaPoint2 = GeometricSpace.EncodeVGa.VectorAsXGaVector(point2);

        //var p1Dual = GeometricSpace.Eo + vgaPoint1;
        //var p2Dual = GeometricSpace.Eo + vgaPoint2;

        //var pgaLine = p1Dual.Op(p2Dual).PGaUnDual();

        //var p1 = p1Dual.PGaUnDual();
        //var p2 = p2Dual.PGaUnDual();

        //return (p1 + p2).Gp(pgaLine).VectorPartToConformalBlade(GeometricSpace);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidPlane3D(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        GeometricSpace.ValidateIs5D();

        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);

        //var vgaPoint1 = GeometricSpace.EncodeVGa.VectorAsXGaVector(point1);
        //var vgaPoint2 = GeometricSpace.EncodeVGa.VectorAsXGaVector(point2);

        //var p1Dual = GeometricSpace.Eo + vgaPoint1;
        //var p2Dual = GeometricSpace.Eo + vgaPoint2;

        //var pgaLine = p1Dual.Op(p2Dual).PGaUnDual();

        //var p1 = p1Dual.PGaUnDual();
        //var p2 = p2Dual.PGaUnDual();

        //return (p1 + p2).Gp(pgaLine).VectorPartToConformalBlade(GeometricSpace);
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidHyperPlane(double[] point1, double[] point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2.VectorSubtract(point1);

        return HyperPlane(distance, normal);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidHyperPlane(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidHyperPlane(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidHyperPlane(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalMidHyperPlane(RealVector point1, RealVector point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);
    }

    
    /// <summary>
    /// Encode the 2D PGA line normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalLine2D(double[] point1, double[] point2, double t)
    {
        return NormalLine2D(
            LinFloat64Vector2D.Create(point1),
            LinFloat64Vector2D.Create(point2),
            t
        );
    }

    /// <summary>
    /// Encode the 2D PGA line normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalLine2D(LinFloat64Vector2D point1, LinFloat64Vector2D point2, double t)
    {
        GeometricSpace.ValidateIs4D();

        var normal = 
            point2 - point1;

        var distance = 
            -(point1.VectorDot(normal) + t * normal.L2NormSquared());
        
        return HyperPlane(distance, normal);
    }


    /// <summary>
    /// Encode the 3D PGA plane normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalPlane3D(double[] point1, double[] point2, double t)
    {
        return NormalPlane3D(
            LinFloat64Vector3D.Create(point1),
            LinFloat64Vector3D.Create(point2),
            t
        );
    }
    
    /// <summary>
    /// Encode the 3D PGA plane normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalPlane3D(LinFloat64Vector2D point1, LinFloat64Vector2D point2, double t)
    {
        GeometricSpace.ValidateIs5D();

        var normal = 
            point2 - point1;

        var distance = 
            -(point1.VectorDot(normal) + t * normal.L2NormSquared());
        
        return HyperPlane(distance, normal);
    }

    /// <summary>
    /// Encode the 3D PGA plane normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalPlane3D(LinFloat64Vector3D point1, LinFloat64Vector3D point2, double t)
    {
        GeometricSpace.ValidateIs5D();

        var normal = 
            point2 - point1;

        var distance = 
            -(point1.VectorDot(normal) + t * normal.L2NormSquared());
        
        return HyperPlane(distance, normal);
    }


    /// <summary>
    /// Encode the PGA hyperplane normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalHyperPlane(double[] point1, double[] point2, double t)
    {
        var normal = 
            point2.VectorSubtract(point1);

        var distance = 
            -(point1.VectorDot(normal) + t * normal.L2NormSquared());
        
        return HyperPlane(distance, normal);
    }
    
    /// <summary>
    /// Encode the PGA hyperplane normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalHyperPlane(LinFloat64Vector2D point1, LinFloat64Vector2D point2, double t)
    {
        var normal = 
            point2 - point1;

        var distance = 
            -(point1.VectorDot(normal) + t * normal.L2NormSquared());
        
        return HyperPlane(distance, normal);
    }

    /// <summary>
    /// Encode the PGA hyperplane normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalHyperPlane(LinFloat64Vector3D point1, LinFloat64Vector3D point2, double t)
    {
        var normal = 
            point2 - point1;

        var distance = 
            -(point1.VectorDot(normal) + t * normal.L2NormSquared());
        
        return HyperPlane(distance, normal);
    }

    /// <summary>
    /// Encode the PGA hyperplane normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalHyperPlane(LinFloat64Vector point1, LinFloat64Vector point2, double t)
    {
        var normal = 
            point2 - point1;

        var distance = 
            -(point1.VectorDot(normal) + t * normal.L2NormSquared());
        
        return HyperPlane(distance, normal);
    }

    /// <summary>
    /// Encode the PGA hyperplane normal to the line between two points and
    /// passing through an affine combination of them given by input t
    /// </summary>
    /// <param name="t"></param>
    /// <param name="point1"></param>
    /// <param name="point2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade NormalHyperPlane(RealVector point1, RealVector point2, double t)
    {
        var normal = 
            point2 - point1;

        var distance = 
            -(point1.DotProduct(normal) + t * normal.L2NormSquared());
        
        return HyperPlane(distance, normal);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, double normalX, double normalY)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(normalX, normalY);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, double normalX, double normalY, double normalZ)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(normalX, normalY, normalZ);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, double[] normal)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= normal.Length);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, LinFloat64Vector2D normal)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, LinFloat64Vector3D normal)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, LinFloat64Vector normal)
    {
        var vgaNormal = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperPlane(double distance, RealVector normal)
    {
        var vgaNormal = 
            GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade FlatFromPoints(params RealVector[] pointArray)
    {
        return pointArray
            .Select(point => 
                GeometricSpace.Eo + GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point)
            ).Op().PGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade FlatFromPoints(IEnumerable<RealVector> pointArray)
    {
        return pointArray
            .Select(point => 
                GeometricSpace.Eo + GeometricSpace.EncodeVGa.MinkowskiVectorSubspace(point)
            ).Op().PGaUnDual();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(params double[] vector)
    {
        var similitude = SpaceEncoder.PGaTranslation(
            vector.ToMathNetVector()
        );
        
        return new Float64ConformalVersor(
            GeometricSpace,
            similitude
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(LinFloat64Vector2D vector)
    {
        var similitude = SpaceEncoder.PGaTranslation(
            vector.ToMathNetVector()
        );
        
        return new Float64ConformalVersor(
            GeometricSpace,
            similitude
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(LinFloat64Vector3D vector)
    {
        var similitude = SpaceEncoder.PGaTranslation(
            vector.ToMathNetVector()
        );
        
        return new Float64ConformalVersor(
            GeometricSpace,
            similitude
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(LinFloat64Vector vector)
    {
        var similitude = SpaceEncoder.PGaTranslation(
            vector.ToMathNetVector()
        );
        
        return new Float64ConformalVersor(
            GeometricSpace,
            similitude
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Translation(RealVector vector)
    {
        var similitude = SpaceEncoder.PGaTranslation(
            vector
        );
        
        return new Float64ConformalVersor(
            GeometricSpace,
            similitude
        );
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation2D(ILinFloat64Angle angle, ILinFloat64Vector2D axisPoint)
    {
        GeometricSpace.ValidateIs4D();
        
        var similitude = SpaceEncoder.PGaEuclideanRotationAroundPoint2D(
            axisPoint,
            angle.ToPolarAngle()
        );
        
        return new Float64ConformalVersor(
            GeometricSpace,
            similitude
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation3D(ILinFloat64Angle angle, ILinFloat64Vector3D axisPoint, ILinFloat64Vector3D axisDirection)
    {
        GeometricSpace.ValidateIs5D();
        
        var similitude = SpaceEncoder.PGaEuclideanRotationAroundAxis3D(
            axisPoint,
            axisDirection,
            angle.ToPolarAngle()
        );
        
        return new Float64ConformalVersor(
            GeometricSpace,
            similitude
        );
    }
    
}