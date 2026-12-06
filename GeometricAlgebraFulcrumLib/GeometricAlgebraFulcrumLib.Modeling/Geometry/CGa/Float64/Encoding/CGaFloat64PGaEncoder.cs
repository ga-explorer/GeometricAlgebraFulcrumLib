using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Versors;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.Matrices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;


namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Encoding;

public class CGaFloat64PGaEncoder :
    CGaFloat64EncoderBase
{
    internal CGaFloat64PGaEncoder(CGaFloat64GeometricSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(double pointX, double pointY)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return Point(
            GeometricSpace.EuclideanProcessor.Vector(pointX, pointY)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(double pointX, double pointY, double pointZ)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return Point(
            GeometricSpace.EuclideanProcessor.Vector(pointX, pointY, pointZ)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(params double[] point)
    {
        return Point(
            point.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector2D point)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return Point(
            point.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector3D point)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return Point(
            point.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector point)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= point.VSpaceDimensions);

        return Point(
            point.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(XGaFloat64Vector point)
    {
        var vgaPoint = 
            GeometricSpace.EncodeVGa.XGaVector(point);

        return (GeometricSpace.Eo + vgaPoint).PGaUnDual();
        //return (Ie + VGaDual(vgaPoint).Op(Eo)).GetKVectorPart(Ie.Grade);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(double[] point, double[] direction)
    {
        return Line(
            point.ToXGaVector(),
            direction.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(LinFloat64Vector2D point, LinFloat64Vector2D direction)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return Line(
            point.ToXGaVector(),
            direction.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(LinFloat64Vector3D point, LinFloat64Vector3D direction)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return Line(
            point.ToXGaVector(),
            direction.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(LinFloat64Vector point, LinFloat64Vector direction)
    {
        return Line(
            point.ToXGaVector(),
            direction.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Line(XGaFloat64Vector point, XGaFloat64Vector direction)
    {
        var vgaPoint = 
            GeometricSpace.EncodeVGa.XGaVector(point);

        var vgaDirection = 
            GeometricSpace.EncodeVGa.XGaVector(direction);

        var p1 = GeometricSpace.Eo + vgaPoint;
        var p2 = p1 + vgaDirection;

        return p1.Op(p2).PGaUnDual();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(double[] point1, double[] point2)
    {
        return LineFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return LineFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return LineFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        return LineFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade LineFromPoints(XGaFloat64Vector point1, XGaFloat64Vector point2)
    {
        var vgaPoint1 = 
            GeometricSpace.EncodeVGa.XGaVector(point1);

        var vgaPoint2 = 
            GeometricSpace.EncodeVGa.XGaVector(point2);

        var p1 = GeometricSpace.Eo + vgaPoint1;
        var p2 = GeometricSpace.Eo + vgaPoint2;

        return p1.Op(p2).PGaUnDual();
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PlaneFromPoints(double[] point1, double[] point2, double[] point3)
    {
        return PlaneFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector(),
            point3.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PlaneFromPoints(LinFloat64Vector2D point1, LinFloat64Vector2D point2, LinFloat64Vector2D point3)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        return PlaneFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector(),
            point3.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PlaneFromPoints(LinFloat64Vector3D point1, LinFloat64Vector3D point2, LinFloat64Vector3D point3)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        return PlaneFromPoints(
            point1.ToXGaVector(),
            point2.ToXGaVector(),
            point3.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PlaneFromPoints(XGaFloat64Vector point1, XGaFloat64Vector point2, XGaFloat64Vector point3)
    {
        var vgaPoint1 = GeometricSpace.EncodeVGa.XGaVector(point1);
        var vgaPoint2 = GeometricSpace.EncodeVGa.XGaVector(point2);
        var vgaPoint3 = GeometricSpace.EncodeVGa.XGaVector(point3);

        var p1 = GeometricSpace.Eo + vgaPoint1;
        var p2 = GeometricSpace.Eo + vgaPoint2;
        var p3 = GeometricSpace.Eo + vgaPoint3;

        return p1.Op(p2).Op(p3).PGaUnDual();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade NormalMidLine2D(double[] point1, double[] point2)
    {
        return NormalMidLine2D(
            LinFloat64Vector2D.Create(point1),
            LinFloat64Vector2D.Create(point2)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade NormalMidLine2D(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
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
    public CGaFloat64Blade NormalMidPlane3D(double[] point1, double[] point2)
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
    public CGaFloat64Blade NormalMidPlane3D(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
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
    public CGaFloat64Blade NormalMidPlane3D(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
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
    public CGaFloat64Blade NormalMidHyperPlane(double[] point1, double[] point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2.VectorSubtract(point1);

        return HyperPlane(distance, normal);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade NormalMidHyperPlane(LinFloat64Vector2D point1, LinFloat64Vector2D point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade NormalMidHyperPlane(LinFloat64Vector3D point1, LinFloat64Vector3D point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade NormalMidHyperPlane(LinFloat64Vector point1, LinFloat64Vector point2)
    {
        var distance = 
            -0.5 * (point2.L2NormSquared() - point1.L2NormSquared());
        
        var normal = 
            point2 - point1;

        return HyperPlane(distance, normal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade NormalMidHyperPlane(XGaFloat64Vector point1, XGaFloat64Vector point2)
    {
        var distance = 
            -0.5 * (point2.EMagnitudeSquared() - point1.EMagnitudeSquared());
        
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
    public CGaFloat64Blade NormalLine2D(double[] point1, double[] point2, double t)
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
    public CGaFloat64Blade NormalLine2D(LinFloat64Vector2D point1, LinFloat64Vector2D point2, double t)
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
    public CGaFloat64Blade NormalPlane3D(double[] point1, double[] point2, double t)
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
    public CGaFloat64Blade NormalPlane3D(LinFloat64Vector2D point1, LinFloat64Vector2D point2, double t)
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
    public CGaFloat64Blade NormalPlane3D(LinFloat64Vector3D point1, LinFloat64Vector3D point2, double t)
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
    public CGaFloat64Blade NormalHyperPlane(double[] point1, double[] point2, double t)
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
    public CGaFloat64Blade NormalHyperPlane(LinFloat64Vector2D point1, LinFloat64Vector2D point2, double t)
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
    public CGaFloat64Blade NormalHyperPlane(LinFloat64Vector3D point1, LinFloat64Vector3D point2, double t)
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
    public CGaFloat64Blade NormalHyperPlane(LinFloat64Vector point1, LinFloat64Vector point2, double t)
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
    public CGaFloat64Blade NormalHyperPlane(XGaFloat64Vector point1, XGaFloat64Vector point2, double t)
    {
        var normal = 
            point2 - point1;

        var distance = 
            -(point1.ESp(normal) + t * normal.EMagnitudeSquared());
        
        return HyperPlane(distance, normal);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, double normalX, double normalY)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.XGaVector(normalX, normalY);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, double normalX, double normalY, double normalZ)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.XGaVector(normalX, normalY, normalZ);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, double[] normal)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= normal.Length);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.XGaVector(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, LinFloat64Vector2D normal)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 4);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.XGaVector(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, LinFloat64Vector3D normal)
    {
        Debug.Assert(GeometricSpace.VSpaceDimensions >= 5);

        var vgaNormal = 
            GeometricSpace.EncodeVGa.XGaVector(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, LinFloat64Vector normal)
    {
        var vgaNormal = 
            GeometricSpace.EncodeVGa.XGaVector(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperPlane(double distance, XGaFloat64Vector normal)
    {
        var vgaNormal = 
            GeometricSpace.EncodeVGa.XGaVector(normal);

        return distance * GeometricSpace.Eo + vgaNormal;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade FlatFromPoints(params XGaFloat64Vector[] pointArray)
    {
        return pointArray
            .Select(point => 
                GeometricSpace.Eo + GeometricSpace.EncodeVGa.XGaVector(point)
            ).Op().PGaUnDual();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade FlatFromPoints(IEnumerable<XGaFloat64Vector> pointArray)
    {
        return pointArray
            .Select(point => 
                GeometricSpace.Eo + GeometricSpace.EncodeVGa.XGaVector(point)
            ).Op().PGaUnDual();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Translation(params double[] vector)
    {
        var vgaVector = GeometricSpace.EncodeVGa.XGaVector(vector);

        return new CGaFloat64Versor(
            GeometricSpace,
            1 - 0.5d * GeometricSpace.EoVector.Op(vgaVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Translation(LinFloat64Vector2D vector)
    {
        var vgaVector = GeometricSpace.EncodeVGa.XGaVector(vector);

        return new CGaFloat64Versor(
            GeometricSpace,
            1 - 0.5d * GeometricSpace.EoVector.Op(vgaVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Translation(LinFloat64Vector3D vector)
    {
        var vgaVector = GeometricSpace.EncodeVGa.XGaVector(vector);

        return new CGaFloat64Versor(
            GeometricSpace,
            1 - 0.5d * GeometricSpace.EoVector.Op(vgaVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Translation(LinFloat64Vector vector)
    {
        var vgaVector = GeometricSpace.EncodeVGa.XGaVector(vector);

        return new CGaFloat64Versor(
            GeometricSpace,
            1 - 0.5d * GeometricSpace.EoVector.Op(vgaVector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Translation(XGaFloat64Vector vector)
    {
        var vgaVector = GeometricSpace.EncodeVGa.XGaVector(vector);

        return new CGaFloat64Versor(
            GeometricSpace,
            1 - 0.5d * GeometricSpace.EoVector.Op(vgaVector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Rotation2D(double angleRadians, double[] axisPoint)
    {
        GeometricSpace.ValidateIs4D();
        axisPoint.ValidateLength(2);

        return Rotation2D(
            angleRadians.RadiansToDirectedAngle(),
            LinFloat64Vector2D.Create(axisPoint[0], axisPoint[1])
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Rotation2D(ILinFloat64Angle angle, LinFloat64Vector2D axisPoint)
    {
        GeometricSpace.ValidateIs4D();

        var (halfAngleCos, halfAngleSin) = 
            angle.HalfPolarAngle();

        var pgaAxis =
            Point(axisPoint);

        return new CGaFloat64Versor(
            GeometricSpace,
            halfAngleCos + halfAngleSin * pgaAxis.InternalKVector
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Rotation3D(double angleRadians, double[] axisPoint, double[] axisDirection)
    {
        return Rotation3D(
            angleRadians.RadiansToDirectedAngle(),
            LinFloat64Vector3D.Create(axisPoint),
            LinFloat64Vector3D.Create(axisDirection)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Rotation3D(ILinFloat64Angle angle, LinFloat64Vector3D axisPoint, LinFloat64Vector3D axisDirection)
    {
        GeometricSpace.ValidateIs5D();

        var (halfAngleCos, halfAngleSin) = 
            angle.HalfPolarAngle();

        var pgaAxis = Line(axisPoint, axisDirection);

        return new CGaFloat64Versor(
            GeometricSpace,
            halfAngleCos + halfAngleSin * pgaAxis.InternalKVector
        );
    }
}