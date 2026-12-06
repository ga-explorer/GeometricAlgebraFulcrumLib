using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Blades;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using System.Runtime.CompilerServices;


namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Encoding;

public class CGaFloat64IpnsRoundEncoder :
    CGaFloat64EncoderBase
{
    internal CGaFloat64IpnsRoundEncoder(CGaFloat64GeometricSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(double pointX, double pointY)
    {
        var p =
            GeometricSpace.Encode.VGa.XGaVector(pointX, pointY);

        var pNormSquared =
            pointX * pointX +
            pointY * pointY;

        var kVector =
            GeometricSpace.EoVector +
            p +
            0.5d * pNormSquared * GeometricSpace.EiVector;

        return new CGaFloat64Blade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(double pointX, double pointY, double pointZ)
    {
        var p =
            GeometricSpace.Encode.VGa.XGaVector(pointX, pointY, pointZ);

        var pNormSquared =
            pointX * pointX +
            pointY * pointY +
            pointZ * pointZ;

        var kVector =
            GeometricSpace.EoVector +
            p +
            0.5d * pNormSquared * GeometricSpace.EiVector;

        return new CGaFloat64Blade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(params double[] point)
    {
        return Point(point.ToXGaVector());
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector2D point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.XGaVector(point);

        var kVector =
            GeometricSpace.EoVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.EiVector;

        return new CGaFloat64Blade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector3D point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.XGaVector(point);

        var kVector =
            GeometricSpace.EoVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.EiVector;

        return new CGaFloat64Blade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(LinFloat64Vector point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.XGaVector(point);

        var kVector =
            GeometricSpace.EoVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.EiVector;

        return new CGaFloat64Blade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Point(XGaFloat64Vector point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.XGaVector(point);

        var kVector =
            GeometricSpace.EoVector +
            vgaPoint +
            0.5d * point.MagnitudeSquared() * GeometricSpace.EiVector;

        return new CGaFloat64Blade(GeometricSpace, kVector);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PointPair(double radiusSquared, double[] center, double[] egaDirection)
    {
        var direction =
            egaDirection
                .EncodeVGaVector(GeometricSpace)
                .VGaDual()
                .GradeInvolution();

        return (GeometricSpace.Eo - 0.5 * radiusSquared * GeometricSpace.Ei)
            .Op(direction)
            .TranslateBy(center.ToXGaVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade PointPair(double radiusSquared, XGaFloat64Vector center, XGaFloat64Vector egaDirection)
    {
        var direction =
            egaDirection
                .EncodeVGaVector(GeometricSpace)
                .VGaDual()
                .GradeInvolution();

        return (GeometricSpace.Eo - 0.5 * radiusSquared * GeometricSpace.Ei)
            .Op(direction)
            .TranslateBy(center);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealPointPair(double radius, double[] center, double[] egaDirection)
    {
        return PointPair(
            radius * radius,
            center,
            egaDirection
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealPointPair(double radius, XGaFloat64Vector center, XGaFloat64Vector egaDirection)
    {
        return PointPair(
            radius * radius,
            center,
            egaDirection
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryPointPair(double radius, double[] center, double[] egaDirection)
    {
        return PointPair(
            -radius * radius,
            center,
            egaDirection
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryPointPair(double radius, XGaFloat64Vector center, XGaFloat64Vector egaDirection)
    {
        return PointPair(
            -radius * radius,
            center,
            egaDirection
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle2D(double radiusSquared, double centerX, double centerY)
    {
        GeometricSpace.ValidateIs4D();

        return HyperSphere(
            radiusSquared,
            LinFloat64Vector2D.Create(centerX, centerY).ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle2D(double radiusSquared, LinFloat64Vector2D center)
    {
        GeometricSpace.ValidateIs4D();

        return HyperSphere(
            radiusSquared,
            center.ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle2D(double radiusSquared, LinFloat64Vector2D center, LinFloat64Bivector2D egaBivector)
    {
        return Circle(
            radiusSquared,
            center.ToXGaVector(),
            egaBivector.ToXGaBivector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealCircle2D(double radius, double centerX, double centerY)
    {
        GeometricSpace.ValidateIs4D();

        return RealHyperSphere(
            radius,
            LinFloat64Vector2D.Create(centerX, centerY).ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealCircle2D(double radius, LinFloat64Vector2D center)
    {
        GeometricSpace.ValidateIs4D();

        return RealHyperSphere(
            radius,
            center.ToXGaVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryCircle2D(double radius, double centerX, double centerY)
    {
        GeometricSpace.ValidateIs4D();

        return ImaginaryHyperSphere(
            radius,
            LinFloat64Vector2D.Create(centerX, centerY).ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryCircle2D(double radius, LinFloat64Vector2D center)
    {
        GeometricSpace.ValidateIs4D();

        return ImaginaryHyperSphere(
            radius,
            center.ToXGaVector()
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle3D(double radiusSquared, double[] center, double[] egaNormal)
    {
        center.ValidateLength(3);  
        egaNormal.ValidateLength(3); 

        return Circle(
            radiusSquared,
            center.ToXGaVector(),
            egaNormal.ToLinVector3D().NormalToDirection3D().ToXGaBivector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle3D(double radiusSquared, LinFloat64Vector3D center, LinFloat64Vector3D egaNormal)
    {
        return Circle(
            radiusSquared,
            center.ToXGaVector(),
            egaNormal.NormalToDirection3D().ToXGaBivector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle3D(double radiusSquared, LinFloat64Vector3D center, LinFloat64Bivector3D egaBivector)
    {
        return Circle(
            radiusSquared,
            center.ToXGaVector(),
            egaBivector.ToXGaBivector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Circle(double radiusSquared, XGaFloat64Vector center, XGaFloat64Bivector egaDirection)
    {
        var direction =
            egaDirection
                .EncodeVGaBlade(GeometricSpace)
                .VGaDual()
                .GradeInvolution();

        return (GeometricSpace.Eo - 0.5 * radiusSquared * GeometricSpace.Ei)
            .Op(direction)
            .TranslateBy(center);
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealCircle3D(double radius, double[] center, double[] egaNormalVector)
    {
        return RealCircle(
            radius,
            center.ToXGaVector(),
            egaNormalVector.ToLinVector3D().NormalToDirection3D().ToXGaBivector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealCircle3D(double radius, LinFloat64Vector3D center, LinFloat64Vector3D egaNormalVector)
    {
        return RealCircle(
            radius,
            center.ToXGaVector(),
            egaNormalVector.NormalToDirection3D().ToXGaBivector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealCircle3D(double radius, LinFloat64Vector3D center, LinFloat64Bivector3D egaBivector)
    {
        return RealCircle(
            radius,
            center.ToXGaVector(),
            egaBivector.ToXGaBivector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealCircle(double radius, XGaFloat64Vector center, XGaFloat64Bivector egaDirection)
    {
        return Circle(
            radius * radius,
            center,
            egaDirection
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryCircle3D(double radius, double[] center, double[] egaNormalVector)
    {
        return ImaginaryCircle(
            radius,
            center.ToXGaVector(),
            egaNormalVector.ToLinVector3D().NormalToDirection3D().ToXGaBivector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryCircle3D(double radius, LinFloat64Vector3D center, LinFloat64Vector3D egaNormalVector)
    {
        return ImaginaryCircle(
            radius,
            center.ToXGaVector(),
            egaNormalVector.NormalToDirection3D().ToXGaBivector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryCircle3D(double radius, LinFloat64Vector3D center, LinFloat64Bivector3D egaBivector)
    {
        return ImaginaryCircle(
            radius,
            center.ToXGaVector(),
            egaBivector.ToXGaBivector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryCircle(double radius, XGaFloat64Vector center, XGaFloat64Bivector egaDirection)
    {
        return Circle(
            -radius * radius,
            center,
            egaDirection
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Sphere3D(double radiusSquared, double centerX, double centerY, double centerZ)
    {
        return HyperSphere(
            radiusSquared,
            LinFloat64Vector3D.Create(centerX, centerY, centerZ).ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Sphere3D(double radiusSquared, double[] center)
    {
        GeometricSpace.ValidateIs5D();

        return HyperSphere(
            radiusSquared,
            center.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Sphere3D(double radiusSquared, LinFloat64Vector3D center)
    {
        GeometricSpace.ValidateIs5D();

        return HyperSphere(
            radiusSquared,
            center.ToXGaVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealSphere3D(double radius, double centerX, double centerY, double centerZ)
    {
        GeometricSpace.ValidateIs5D();

        return RealHyperSphere(
            radius,
            LinFloat64Vector3D.Create(centerX, centerY, centerZ).ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealSphere3D(double radius, double[] center)
    {
        GeometricSpace.ValidateIs5D();

        return RealHyperSphere(
            radius,
            center.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealSphere3D(double radius, LinFloat64Vector3D center)
    {
        GeometricSpace.ValidateIs5D();

        return RealHyperSphere(
            radius,
            center.ToXGaVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginarySphere3D(double radius, double centerX, double centerY, double centerZ)
    {
        GeometricSpace.ValidateIs5D();

        return ImaginaryHyperSphere(
            radius,
            LinFloat64Vector3D.Create(centerX, centerY, centerZ).ToXGaVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginarySphere3D(double radius, double[] center)
    {
        GeometricSpace.ValidateIs5D();

        return ImaginaryHyperSphere(
            radius,
            center.ToXGaVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginarySphere3D(double radius, LinFloat64Vector3D center)
    {
        GeometricSpace.ValidateIs5D();

        return ImaginaryHyperSphere(
            radius,
            center.ToXGaVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperSphere(double radiusSquared)
    {
        return GeometricSpace.Eo - 0.5d * radiusSquared * GeometricSpace.Ei;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperSphere(double radiusSquared, double[] center)
    {
        var c = Point(center);

        return c - 0.5d * radiusSquared * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade HyperSphere(double radiusSquared, XGaFloat64Vector center)
    {
        var c = Point(center);

        return c - 0.5d * radiusSquared * GeometricSpace.Ei;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealUnitHyperSphere()
    {
        return GeometricSpace.Eo - 0.5d * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealHyperSphere(double radius)
    {
        return GeometricSpace.Eo - 0.5d * radius * radius * GeometricSpace.Ei;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealHyperSphere(double radius, double[] center)
    {
        var c = Point(center);

        return c - 0.5d * radius * radius * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade RealHyperSphere(double radius, XGaFloat64Vector center)
    {
        var c = Point(center);

        return c - 0.5d * radius * radius * GeometricSpace.Ei;
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryUnitHyperSphere()
    {
        return GeometricSpace.Eo + 0.5d * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryHyperSphere(double radius)
    {
        return GeometricSpace.Eo + 0.5d * radius * radius * GeometricSpace.Ei;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryHyperSphere(double radius, double[] center)
    {
        var c = Point(center);

        return c + 0.5d * radius * radius * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade ImaginaryHyperSphere(double radius, XGaFloat64Vector center)
    {
        var c = Point(center);

        return c + 0.5d * radius * radius * GeometricSpace.Ei;
    }
    
}