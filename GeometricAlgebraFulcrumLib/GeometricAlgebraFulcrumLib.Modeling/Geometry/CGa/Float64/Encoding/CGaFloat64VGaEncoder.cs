using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.GeometricAlgebra.Float64.Multivectors;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Versors;


namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.CGa.Float64.Encoding;

public class CGaFloat64VGaEncoder :
    CGaFloat64EncoderBase
{
    internal CGaFloat64VGaEncoder(CGaFloat64GeometricSpace geometricSpace) 
        : base(geometricSpace)
    {
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Vector XGaVector(double x, double y)
    {
        GeometricSpace.ValidateIs4DOrMore();

        return GeometricSpace.ConformalProcessor.Vector(0, 0, x, y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Vector XGaVector(ILinFloat64Vector2D mv)
    {
        GeometricSpace.ValidateIs4DOrMore();

        return GeometricSpace.ConformalProcessor.Vector(0, 0, mv.X, mv.Y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Vector XGaVector(double x, double y, double z)
    {
        GeometricSpace.ValidateIs5DOrMore();

        return GeometricSpace.ConformalProcessor.Vector(0, 0, x, y, z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Vector XGaVector(ILinFloat64Vector3D mv)
    {
        GeometricSpace.ValidateIs5DOrMore();

        return GeometricSpace.ConformalProcessor.Vector(0, 0, mv.X, mv.Y, mv.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Vector XGaVector(LinFloat64Vector mv)
    {
        var composer = GeometricSpace.ConformalProcessor.CreateVectorComposer();

        foreach (var (index, scalar) in mv.IndexScalarPairs)
            composer.SetVectorTerm(index + 2, scalar);

        return composer.GetVector();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Vector XGaVector(params double[] mv)
    {
        var composer = GeometricSpace.ConformalProcessor.CreateVectorComposer();

        var index = 0;
        foreach (var scalar in mv)
        {
            composer.SetVectorTerm(index + 2, scalar);
            index++;
        }

        return composer.GetVector();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Vector XGaVector(IEnumerable<double> mv)
    {
        var composer = GeometricSpace.ConformalProcessor.CreateVectorComposer();

        var index = 0;
        foreach (var scalar in mv)
        {
            composer.SetVectorTerm(index + 2, scalar);
            index++;
        }

        return composer.GetVector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Vector XGaVector(XGaFloat64Vector mv)
    {
        Debug.Assert(mv.Processor.IsEuclidean);

        var composer = GeometricSpace.ConformalProcessor.CreateVectorComposer();

        foreach (var (index, scalar) in mv.IndexScalarPairs)
            composer.SetVectorTerm(index + 2, scalar);

        return composer.GetVector();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Bivector XGaBivector(double xy)
    {
        GeometricSpace.ValidateIs4D();

        return GeometricSpace.ConformalProcessor
            .CreateBivectorComposer()
            .SetBivectorTerm(2, 3, xy)
            .GetBivector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Bivector XGaBivector(LinFloat64Bivector2D bivector)
    {
        GeometricSpace.ValidateIs4D();

        return GeometricSpace.ConformalProcessor
            .CreateBivectorComposer()
            .SetBivectorTerm(2, 3, bivector.Xy)
            .GetBivector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Bivector XGaBivector(double xy, double xz, double yz)
    {
        GeometricSpace.ValidateIs5D();

        return GeometricSpace.ConformalProcessor
            .CreateBivectorComposer()
            .SetBivectorTerm(2, 3, xy)
            .SetBivectorTerm(2, 4, xz)
            .SetBivectorTerm(3, 4, yz)
            .GetBivector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Bivector XGaBivector(LinFloat64Bivector3D bivector)
    {
        GeometricSpace.ValidateIs5D();

        return GeometricSpace.ConformalProcessor
            .CreateBivectorComposer()
            .SetBivectorTerm(2, 3, bivector.Xy)
            .SetBivectorTerm(2, 4, bivector.Xz)
            .SetBivectorTerm(3, 4, bivector.Yz)
            .GetBivector();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64Bivector XGaBivector(XGaFloat64Bivector mv)
    {
        Debug.Assert(mv.Processor.IsEuclidean);

        var composer = GeometricSpace.ConformalProcessor.CreateBivectorComposer();

        foreach (var (id, scalar) in mv.IdScalarPairs)
            composer.SetTerm(id.ShiftIndices(2), scalar);

        return composer.GetBivector();
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64KVector XGaTrivector(double xyzScalar)
    {
        GeometricSpace.ValidateIs5D();

        return xyzScalar * GeometricSpace.Ie.InternalKVector;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64KVector XGaTrivector(LinFloat64Trivector3D trivector)
    {
        GeometricSpace.ValidateIs5D();

        return trivector.Scalar123 * GeometricSpace.Ie.InternalKVector;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal XGaFloat64KVector XGaKVector(XGaFloat64KVector mv)
    {
        Debug.Assert(mv.Processor.IsEuclidean);

        var composer = GeometricSpace.ConformalProcessor.CreateKVectorComposer(mv.Grade);

        foreach (var (id, scalar) in mv.IdScalarPairs)
            composer.SetTerm(id.ShiftIndices(2), scalar);

        return composer.GetKVector();
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(double x, double y)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaVector(x, y)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(ILinFloat64Vector2D mv)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaVector(mv)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(double x, double y, double z)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaVector(x, y, z)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(ILinFloat64Vector3D mv)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaVector(mv)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(LinFloat64Vector mv)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaVector(mv)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(params double[] mvScalars)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaVector(mvScalars)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(IEnumerable<double> mvScalars)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaVector(mvScalars)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Vector(XGaFloat64Vector mv)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaVector(mv)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Bivector(double xy)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaBivector(xy)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Bivector(LinFloat64Bivector2D bivector)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaBivector(bivector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Bivector(double xy, double xz, double yz)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaBivector(xy, xz, yz)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Bivector(LinFloat64Bivector3D bivector)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaBivector(bivector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Bivector(XGaFloat64Bivector mv)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaBivector(mv)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Trivector(double xyzScalar)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaTrivector(xyzScalar)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Trivector(LinFloat64Trivector3D trivector)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaTrivector(trivector)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Blade Blade(XGaFloat64KVector mv)
    {
        return new CGaFloat64Blade(
            GeometricSpace,
            XGaKVector(mv)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Rotation(ILinFloat64Angle angle, double bivectorXy = 1d)
    {
        GeometricSpace.ValidateIs4D();

        var (halfAngleCos, halfAngleSin) =
            angle.HalfPolarAngle();

        var scalar = halfAngleCos;
        var bivectorNorm = bivectorXy.Abs();
        var bivectorScalar = halfAngleSin / bivectorNorm;

        return GeometricSpace.ConformalProcessor
            .CreateMultivectorComposer()
            .SetScalarTerm(scalar)
            .SetBivectorTerm(2, 3, bivectorScalar * bivectorXy)
            .GetMultivector()
            .ToConformalCGaVersor(GeometricSpace);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Rotation(ILinFloat64Angle angle, LinFloat64Bivector2D bivector)
    {
        GeometricSpace.ValidateIs4D();

        var (halfAngleCos, halfAngleSin) =
            angle.HalfPolarAngle();

        var scalar = halfAngleCos;
        var bivectorScalar = halfAngleSin / bivector.L2Norm();

        return GeometricSpace.ConformalProcessor
            .CreateMultivectorComposer()
            .SetScalarTerm(scalar)
            .SetBivectorTerm(2, 3, bivectorScalar * bivector.Xy)
            .GetMultivector()
            .ToConformalCGaVersor(GeometricSpace);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Rotation(ILinFloat64Angle angle, double bivectorXy, double bivectorXz, double bivectorYz)
    {
        var (halfAngleCos, halfAngleSin) =
            angle.HalfPolarAngle();

        var scalar = halfAngleCos;
        var bivectorNorm = (bivectorXy * bivectorXy + bivectorXz * bivectorXz + bivectorYz * bivectorYz).Sqrt();
        var bivectorScalar = halfAngleSin / bivectorNorm;

        return GeometricSpace.ConformalProcessor
            .CreateMultivectorComposer()
            .SetScalarTerm(scalar)
            .SetBivectorTerm(2, 3, bivectorScalar * bivectorXy)
            .SetBivectorTerm(2, 4, bivectorScalar * bivectorXz)
            .SetBivectorTerm(3, 4, bivectorScalar * bivectorYz)
            .GetMultivector()
            .ToConformalCGaVersor(GeometricSpace);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CGaFloat64Versor Rotation(ILinFloat64Angle angle, LinFloat64Bivector3D bivector)
    {
        GeometricSpace.ValidateIs5D();

        var (halfAngleCos, halfAngleSin) =
            angle.HalfPolarAngle();

        var scalar = halfAngleCos;
        var bivectorScalar = halfAngleSin / bivector.L2Norm();

        return GeometricSpace.ConformalProcessor
            .CreateMultivectorComposer()
            .SetScalarTerm(scalar)
            .SetBivectorTerm(2, 3, bivectorScalar * bivector.Xy)
            .SetBivectorTerm(2, 4, bivectorScalar * bivector.Xz)
            .SetBivectorTerm(3, 4, bivectorScalar * bivector.Yz)
            .GetMultivector()
            .ToConformalCGaVersor(GeometricSpace);
    }


    
}