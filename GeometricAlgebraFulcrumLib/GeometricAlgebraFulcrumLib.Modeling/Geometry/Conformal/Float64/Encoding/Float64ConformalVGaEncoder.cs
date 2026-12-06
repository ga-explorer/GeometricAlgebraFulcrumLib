using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Versors;
using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Encoding;

public class Float64ConformalVGaEncoder(Float64ConformalSpace geometricSpace) :
    Float64ConformalEncoderBase(geometricSpace)
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiVectorSubspace(double x, double y)
    {
        GeometricSpace.ValidateIs4DOrMore();

        return GeometricSpace.BaseSpaceBase.Vector(x, y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiVectorSubspace(ILinFloat64Vector2D mv)
    {
        GeometricSpace.ValidateIs4DOrMore();

        return GeometricSpace.BaseSpaceBase.Vector(mv.X, mv.Y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiVectorSubspace(double x, double y, double z)
    {
        GeometricSpace.ValidateIs5DOrMore();

        return GeometricSpace.BaseSpaceBase.Vector(x, y, z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiVectorSubspace(ILinFloat64Vector3D mv)
    {
        GeometricSpace.ValidateIs5DOrMore();

        return GeometricSpace.BaseSpaceBase.Vector(mv.X, mv.Y, mv.Z);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiVectorSubspace(LinFloat64Vector mv)
    {
        var vector = mv.ToScalarArray(MinkowskiSpaceBase.Dimensions);

        return GeometricSpace.BaseSpaceBase.Vector(vector);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiVectorSubspace(params double[] mv)
    {
        return GeometricSpace.BaseSpaceBase.Vector(mv);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiVectorSubspace(IEnumerable<double> mv)
    {
        return GeometricSpace.BaseSpaceBase.Vector(mv.ToArray());
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiVectorSubspace(RealVector mv)
    {
        return GeometricSpace.BaseSpaceBase.Vector(mv);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiBivectorSubspace(double xy)
    {
        GeometricSpace.ValidateIs4D();

        return GeometricSpace.BaseSpaceBase.BivectorSubspace2D(xy);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiBivectorSubspace(LinFloat64Bivector2D bivector)
    {
        GeometricSpace.ValidateIs4D();

        return GeometricSpace.BaseSpaceBase.BivectorSubspace2D(bivector.Xy.ScalarValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiBivectorSubspace(double xy, double xz, double yz)
    {
        GeometricSpace.ValidateIs5D();

        return GeometricSpace.BaseSpaceBase.BivectorSubspace3D(xy, xz, yz);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiBivectorSubspace(LinFloat64Bivector3D bivector)
    {
        GeometricSpace.ValidateIs5D();

        return GeometricSpace.BaseSpaceBase.BivectorSubspace3D(bivector.Xy, bivector.Xz, bivector.Yz);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiBivector(EuclideanSubspace mv)
    {
        var m = GeometricSpace.VSpaceDimensions - mv.SpaceDimensions;

        if (m < 2)
            throw new InvalidOperationException();

        return GeometricSpace.BaseSpaceBase.Subspace(
            mv.GetBasisMatrix().AppendZeroRows(m), 
            mv.Weight, 
            true
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiTrivectorSubspace(double xyzScalar)
    {
        GeometricSpace.ValidateIs5D();

        return xyzScalar * GeometricSpace.Ie.MinkowskiSubspaceBase;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiTrivectorSubspace(LinFloat64Trivector3D trivector)
    {
        GeometricSpace.ValidateIs5D();

        return trivector.Scalar123 * GeometricSpace.Ie.MinkowskiSubspaceBase;
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CanonicalSubspace MinkowskiSubspace(EuclideanSubspace mv)
    {
        var m = GeometricSpace.VSpaceDimensions - mv.SpaceDimensions;

        if (m < 2)
            throw new InvalidOperationException();

        return GeometricSpace.BaseSpaceBase.Subspace(
            mv.GetBasisMatrix().AppendZeroRows(m),
            mv.Weight,
            true
        );
    }
    

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(double x, double y)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(x, y)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(ILinFloat64Vector2D mv)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(mv)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(double x, double y, double z)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(x, y, z)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(ILinFloat64Vector3D mv)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(mv)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(LinFloat64Vector mv)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(mv)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(params double[] mvScalars)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(mvScalars)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(IEnumerable<double> mvScalars)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(mvScalars)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(RealVector mv)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(mv)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Vector(EuclideanSubspace mv)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(mv.ToVector())
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Bivector(double xy)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiBivectorSubspace(xy)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Bivector(LinFloat64Bivector2D bivector)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiBivectorSubspace(bivector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Bivector(double xy, double xz, double yz)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiBivectorSubspace(xy, xz, yz)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Bivector(LinFloat64Bivector3D bivector)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiBivectorSubspace(bivector)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Bivector(EuclideanSubspace mv)
    {
        if (mv.Grade != 2)
            throw new InvalidOperationException();

        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspace(mv)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Trivector(double xyzScalar)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiTrivectorSubspace(xyzScalar)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Trivector(LinFloat64Trivector3D trivector)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiTrivectorSubspace(trivector)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Blade(RealVector mv)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiVectorSubspace(mv)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Blade(EuclideanSubspace mv)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspace(mv)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation2D(double angleRadians)
    {
        GeometricSpace.ValidateIs4D();
        
        var similitude = SpaceEncoder.EuclideanRotation2D(
            LinFloat64PolarAngle.FromRadians(angleRadians)
        );
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation2D(ILinFloat64Angle angle, double bivectorXy = 1d)
    {
        GeometricSpace.ValidateIs4D();
        
        var a = angle.ToPolarAngle();
        if (bivectorXy < GeometricSpace.Tolerances.Zero)
            a = a.NegativeAngle();
        
        var similitude = SpaceEncoder.EuclideanRotation2D(a);
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation2D(ILinFloat64Angle angle, LinFloat64Bivector2D bivector)
    {
        GeometricSpace.ValidateIs4D();
        
        var a = angle.ToPolarAngle();
        if (bivector.Xy < GeometricSpace.Tolerances.Zero)
            a = a.NegativeAngle();
        
        var similitude = SpaceEncoder.EuclideanRotation2D(a);
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation3D(ILinFloat64Angle angle, ILinFloat64Vector3D axisVector)
    {
        GeometricSpace.ValidateIs5D();
        
        var similitude = SpaceEncoder.EuclideanRotation3D(
            axisVector,
            angle.ToPolarAngle()
        );
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation3D(ILinFloat64Angle angle, LinFloat64Bivector3D bivector)
    {
        GeometricSpace.ValidateIs5D();
        
        var similitude = SpaceEncoder.EuclideanRotation3D(
            bivector.Dual3D(),
            angle.ToPolarAngle()
        );
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalVersor Rotation(ILinFloat64Angle angle, EuclideanSubspace bivector)
    {
        if (bivector.Grade != 2)
            throw new InvalidOperationException();

        var similitude = SpaceEncoder.EuclideanRotationFromPlaneAngle(
            bivector,
            angle.ToPolarAngle()
        );
        
        return new Float64ConformalVersor(GeometricSpace, similitude);
    }
    
    

    
}