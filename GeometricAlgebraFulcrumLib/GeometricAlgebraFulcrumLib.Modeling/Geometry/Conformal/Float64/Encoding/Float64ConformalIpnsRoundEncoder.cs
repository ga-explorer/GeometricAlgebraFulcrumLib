using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public class Float64ConformalIpnsRoundEncoder :
    Float64ConformalEncoderBase
{
    internal Float64ConformalIpnsRoundEncoder(Float64ConformalSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY)
    {
        var p =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(pointX, pointY);

        var pNormSquared =
            pointX * pointX +
            pointY * pointY;

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            p +
            0.5d * pNormSquared * GeometricSpace.Ei.MinkowskiVector;

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(double pointX, double pointY, double pointZ)
    {
        var p =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(pointX, pointY, pointZ);

        var pNormSquared =
            pointX * pointX +
            pointY * pointY +
            pointZ * pointZ;

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            p +
            0.5d * pNormSquared * GeometricSpace.Ei.MinkowskiVector;

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(params double[] point)
    {
        return Point(point.ToMathNetVector());
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector2D point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector3D point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(LinFloat64Vector point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PointAsVector(LinFloat64Vector2D point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return kVector.ToVector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PointAsVector(LinFloat64Vector3D point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return kVector.ToVector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PointAsVector(LinFloat64Vector point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return kVector.ToVector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public RealVector PointAsVector(RealVector point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return kVector.ToVector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(RealVector point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiVectorSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.L2NormSquared() * GeometricSpace.Ei.MinkowskiVector;

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Point(EuclideanSubspace point)
    {
        var vgaPoint =
            GeometricSpace.Encode.VGa.MinkowskiSubspace(point);

        var kVector =
            GeometricSpace.Eo.MinkowskiVector +
            vgaPoint +
            0.5d * point.MagnitudeSquared() * GeometricSpace.Ei.MinkowskiVector;

        return new Float64ConformalBlade(GeometricSpace, kVector);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PointPair(double radiusSquared, double[] center, double[] egaDirection)
    {
        var direction =
            egaDirection
                .EncodeVGaVector(GeometricSpace)
                .VGaDual()
                .GradeInvolution();

        return (GeometricSpace.Eo - 0.5 * radiusSquared * GeometricSpace.Ei)
            .Op(direction)
            .TranslateBy(center.ToMathNetVector());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade PointPair(double radiusSquared, RealVector center, RealVector egaDirection)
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
    public Float64ConformalBlade RealPointPair(double radius, double[] center, double[] egaDirection)
    {
        return PointPair(
            radius * radius,
            center,
            egaDirection
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealPointPair(double radius, RealVector center, RealVector egaDirection)
    {
        return PointPair(
            radius * radius,
            center,
            egaDirection
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryPointPair(double radius, double[] center, double[] egaDirection)
    {
        return PointPair(
            -radius * radius,
            center,
            egaDirection
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryPointPair(double radius, RealVector center, RealVector egaDirection)
    {
        return PointPair(
            -radius * radius,
            center,
            egaDirection
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle2D(double radiusSquared, double centerX, double centerY)
    {
        GeometricSpace.ValidateIs4D();

        return HyperSphere(
            radiusSquared,
            LinFloat64Vector2D.Create(centerX, centerY).ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle2D(double radiusSquared, LinFloat64Vector2D center)
    {
        GeometricSpace.ValidateIs4D();

        return HyperSphere(
            radiusSquared,
            center.ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle2D(double radiusSquared, LinFloat64Vector2D center, LinFloat64Bivector2D egaBivector)
    {
        return Circle(
            radiusSquared,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace2D(egaBivector)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealCircle2D(double radius, double centerX, double centerY)
    {
        GeometricSpace.ValidateIs4D();

        return RealHyperSphere(
            radius,
            LinFloat64Vector2D.Create(centerX, centerY).ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealCircle2D(double radius, LinFloat64Vector2D center)
    {
        GeometricSpace.ValidateIs4D();

        return RealHyperSphere(
            radius,
            center.ToMathNetVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryCircle2D(double radius, double centerX, double centerY)
    {
        GeometricSpace.ValidateIs4D();

        return ImaginaryHyperSphere(
            radius,
            LinFloat64Vector2D.Create(centerX, centerY).ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryCircle2D(double radius, LinFloat64Vector2D center)
    {
        GeometricSpace.ValidateIs4D();

        return ImaginaryHyperSphere(
            radius,
            center.ToMathNetVector()
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle3D(double radiusSquared, double[] center, double[] egaNormal)
    {
        center.ValidateLength(3);  
        egaNormal.ValidateLength(3); 

        return Circle(
            radiusSquared,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(
                egaNormal.ToLinVector3D().NormalToDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle3D(double radiusSquared, LinFloat64Vector3D center, LinFloat64Vector3D egaNormal)
    {
        return Circle(
            radiusSquared,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(
                egaNormal.NormalToDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle3D(double radiusSquared, LinFloat64Vector3D center, LinFloat64Bivector3D egaBivector)
    {
        return Circle(
            radiusSquared,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(egaBivector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Circle(double radiusSquared, RealVector center, EuclideanSubspace egaDirection)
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
    public Float64ConformalBlade RealCircle3D(double radius, double[] center, double[] egaNormalVector)
    {
        return RealCircle(
            radius,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(
                egaNormalVector.ToLinVector3D().NormalToDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealCircle3D(double radius, LinFloat64Vector3D center, LinFloat64Vector3D egaNormalVector)
    {
        return RealCircle(
            radius,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(
                egaNormalVector.NormalToDirection3D()
            )
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealCircle3D(double radius, LinFloat64Vector3D center, LinFloat64Bivector3D egaBivector)
    {
        return RealCircle(
            radius,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(egaBivector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealCircle(double radius, RealVector center, EuclideanSubspace egaDirection)
    {
        return Circle(
            radius * radius,
            center,
            egaDirection
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryCircle3D(double radius, double[] center, double[] egaNormalVector)
    {
        return ImaginaryCircle(
            radius,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(
                egaNormalVector.ToLinVector3D().NormalToDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryCircle3D(double radius, LinFloat64Vector3D center, LinFloat64Vector3D egaNormalVector)
    {
        return ImaginaryCircle(
            radius,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(
                egaNormalVector.NormalToDirection3D()
            )
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryCircle3D(double radius, LinFloat64Vector3D center, LinFloat64Bivector3D egaBivector)
    {
        return ImaginaryCircle(
            radius,
            center.ToMathNetVector(),
            EuclideanSpaceBase.BivectorSubspace3D(egaBivector)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryCircle(double radius, RealVector center, EuclideanSubspace egaDirection)
    {
        return Circle(
            -radius * radius,
            center,
            egaDirection
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Sphere3D(double radiusSquared, double centerX, double centerY, double centerZ)
    {
        return HyperSphere(
            radiusSquared,
            LinFloat64Vector3D.Create(centerX, centerY, centerZ).ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Sphere3D(double radiusSquared, double[] center)
    {
        GeometricSpace.ValidateIs5D();

        return HyperSphere(
            radiusSquared,
            center.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Sphere3D(double radiusSquared, LinFloat64Vector3D center)
    {
        GeometricSpace.ValidateIs5D();

        return HyperSphere(
            radiusSquared,
            center.ToMathNetVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealSphere3D(double radius, double centerX, double centerY, double centerZ)
    {
        GeometricSpace.ValidateIs5D();

        return RealHyperSphere(
            radius,
            LinFloat64Vector3D.Create(centerX, centerY, centerZ).ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealSphere3D(double radius, double[] center)
    {
        GeometricSpace.ValidateIs5D();

        return RealHyperSphere(
            radius,
            center.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealSphere3D(double radius, LinFloat64Vector3D center)
    {
        GeometricSpace.ValidateIs5D();

        return RealHyperSphere(
            radius,
            center.ToMathNetVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginarySphere3D(double radius, double centerX, double centerY, double centerZ)
    {
        GeometricSpace.ValidateIs5D();

        return ImaginaryHyperSphere(
            radius,
            LinFloat64Vector3D.Create(centerX, centerY, centerZ).ToMathNetVector()
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginarySphere3D(double radius, double[] center)
    {
        GeometricSpace.ValidateIs5D();

        return ImaginaryHyperSphere(
            radius,
            center.ToMathNetVector()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginarySphere3D(double radius, LinFloat64Vector3D center)
    {
        GeometricSpace.ValidateIs5D();

        return ImaginaryHyperSphere(
            radius,
            center.ToMathNetVector()
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphere(double radiusSquared)
    {
        return GeometricSpace.Eo - 0.5d * radiusSquared * GeometricSpace.Ei;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphere(double radiusSquared, double[] center)
    {
        var c = Point(center);

        return c - 0.5d * radiusSquared * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade HyperSphere(double radiusSquared, RealVector center)
    {
        var c = Point(center);

        return c - 0.5d * radiusSquared * GeometricSpace.Ei;
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealUnitHyperSphere()
    {
        return GeometricSpace.Eo - 0.5d * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealHyperSphere(double radius)
    {
        return GeometricSpace.Eo - 0.5d * radius * radius * GeometricSpace.Ei;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealHyperSphere(double radius, double[] center)
    {
        var c = Point(center);

        return c - 0.5d * radius * radius * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade RealHyperSphere(double radius, RealVector center)
    {
        var c = Point(center);

        return c - 0.5d * radius * radius * GeometricSpace.Ei;
    }
    
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryUnitHyperSphere()
    {
        return GeometricSpace.Eo + 0.5d * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryHyperSphere(double radius)
    {
        return GeometricSpace.Eo + 0.5d * radius * radius * GeometricSpace.Ei;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryHyperSphere(double radius, double[] center)
    {
        var c = Point(center);

        return c + 0.5d * radius * radius * GeometricSpace.Ei;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ImaginaryHyperSphere(double radius, RealVector center)
    {
        var c = Point(center);

        return c + 0.5d * radius * radius * GeometricSpace.Ei;
    }
    
}