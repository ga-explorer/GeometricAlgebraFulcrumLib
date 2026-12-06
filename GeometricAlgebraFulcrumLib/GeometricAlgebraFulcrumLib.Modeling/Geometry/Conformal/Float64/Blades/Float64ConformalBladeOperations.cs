using System.Diagnostics;
using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Angles;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Versors;

using RealVector = MathNet.Numerics.LinearAlgebra.Vector<double>;
using RealMatrix = MathNet.Numerics.LinearAlgebra.Matrix<double>;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;

public sealed partial record Float64ConformalBlade
{
    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVectorX"></param>
    /// <param name="translationVectorY"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(double translationVectorX, double translationVectorY)
    {
        return TranslateBy(
            GeometricSpace.EncodeVGa.Vector(
                translationVectorX, 
                translationVectorY
            )
        );
    }
    
    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVectorX"></param>
    /// <param name="translationVectorY"></param>
    /// <param name="translationVectorZ"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(double translationVectorX, double translationVectorY, double translationVectorZ)
    {
        return TranslateBy(
            GeometricSpace.EncodeVGa.Vector(
                translationVectorX, 
                translationVectorY, 
                translationVectorZ
            )
        );
    }
    
    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(params double[] translationVector)
    {
        return TranslateBy(
            GeometricSpace.EncodeVGa.Vector(translationVector)
        );
    }

    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(LinFloat64Vector2D translationVector)
    {
        return TranslateBy(
            GeometricSpace.EncodeVGa.Vector(translationVector)
        );
    }
    
    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(LinFloat64Vector3D translationVector)
    {
        return TranslateBy(
            GeometricSpace.EncodeVGa.Vector(translationVector)
        );
    }

    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(LinFloat64Vector translationVector)
    {
        return TranslateBy(
            GeometricSpace.EncodeVGa.Vector(translationVector)
        );
    }

    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(RealVector translationVector)
    {
        return TranslateBy(
            GeometricSpace.EncodeVGa.Vector(translationVector)
        );
    }

    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(EuclideanSubspace translationVector)
    {
        return TranslateBy(
            GeometricSpace.EncodeVGa.Vector(translationVector)
        );
    }

    /// <summary>
    /// Apply a CGA translation to this CGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslateBy(Float64ConformalBlade translationVector)
    {
        Debug.Assert(
            translationVector.IsVGaVector()
        );

        var versor =
            SpaceEncoder.Translation( 
                translationVector.MinkowskiVector
            );

        return new Float64ConformalBlade(
            GeometricSpace, 
            versor.MapSubspace(MinkowskiSubspaceBase)
        );
    }
    
    /// <summary>
    /// Apply a PGA translation to this PGA blade
    /// </summary>
    /// <param name="translationVectorX"></param>
    /// <param name="translationVectorY"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslatePGaBy(double translationVectorX, double translationVectorY)
    {
        return TranslatePGaBy(
            RealVector.Build.Dense([translationVectorX, translationVectorY])
        );
    }

    /// <summary>
    /// Apply a PGA translation to this PGA blade
    /// </summary>
    /// <param name="translationVectorX"></param>
    /// <param name="translationVectorY"></param>
    /// <param name="translationVectorZ"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslatePGaBy(double translationVectorX, double translationVectorY, double translationVectorZ)
    {
        return TranslatePGaBy(
            RealVector.Build.Dense([translationVectorX, translationVectorY, translationVectorZ])
        );
    }

    /// <summary>
    /// Apply a PGA translation to this PGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslatePGaBy(params double[] translationVector)
    {
        return TranslatePGaBy(
            translationVector.ToMathNetVector()
        );
    }

    /// <summary>
    /// Apply a PGA translation to this PGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslatePGaBy(LinFloat64Vector2D translationVector)
    {
        return TranslatePGaBy(
            translationVector.ToMathNetVector()
        );
    }

    /// <summary>
    /// Apply a PGA translation to this PGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslatePGaBy(LinFloat64Vector3D translationVector)
    {
        return TranslatePGaBy(
            translationVector.ToMathNetVector()
        );
    }

    /// <summary>
    /// Apply a PGA translation to this PGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslatePGaBy(LinFloat64Vector translationVector)
    {
        return TranslatePGaBy(
            translationVector.ToMathNetVector()
        );
    }

    /// <summary>
    /// Apply a PGA translation to this PGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslatePGaBy(RealVector translationVector)
    {
        var similitude = SpaceEncoder.PGaTranslation(translationVector);
        
        return GeometricSpace.Blade(
            similitude.MapSubspace(MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// Apply a PGA translation to this PGA blade
    /// </summary>
    /// <param name="translationVector"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade TranslatePGaBy(Float64ConformalBlade translationVector)
    {
        Debug.Assert(
            IsPGaBlade() &&
            translationVector.IsVGaBlade()
        );

        return TranslatePGaBy(
            translationVector.DecodeVGaDirection.Vector()
        );
    }

    
    /// <summary>
    /// Apply a uniform scaling to this CGA blade
    /// </summary>
    /// <param name="scalingFactor"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ScaleBy(double scalingFactor)
    {
        Debug.Assert(
            scalingFactor.IsValid() &&
            scalingFactor > 0
        );

        var versor =
            SpaceEncoder.Scaling(scalingFactor);

        return new Float64ConformalBlade(GeometricSpace, versor.MapSubspace(MinkowskiSubspaceBase));
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Rotate2DUsing(double angleRadians, double axisPointX, double axisPointY)
    {
        var versor =
            SpaceEncoder.EuclideanRotationAroundPoint2D(
                LinFloat64Vector2D.Create(axisPointX, axisPointY),
                angleRadians.RadiansToPolarAngle()
            );

        return new Float64ConformalBlade(GeometricSpace, versor.MapSubspace(MinkowskiSubspaceBase));
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Rotate2DUsing(ILinFloat64Angle angle, ILinFloat64Vector2D axisPoint)
    {
        var versor =
            SpaceEncoder.EuclideanRotationAroundPoint2D(
                axisPoint,
                angle.ToPolarAngle()
            );

        return new Float64ConformalBlade(GeometricSpace, versor.MapSubspace(MinkowskiSubspaceBase));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade Rotate3DUsing(ILinFloat64Angle angle, ILinFloat64Vector3D axisPoint, ILinFloat64Vector3D axisVector)
    {
        var versor =
            SpaceEncoder.EuclideanRotationAroundAxis3D(
                axisPoint,
                axisVector,
                angle.ToPolarAngle()
            );

        return new Float64ConformalBlade(GeometricSpace, versor.MapSubspace(MinkowskiSubspaceBase));
    }


    /// <summary>
    /// Reflect this CGA OPNS Blade on another CGA OPNS Blade
    /// </summary>
    /// <param name="mirrorBlade"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ReflectOpnsIn(Float64ConformalBlade mirrorBlade)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.OpnsReflectInOpnsSubspace(mirrorBlade.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// Reflect this CGA OPNS Blade on another CGA IPNS Blade
    /// </summary>
    /// <param name="mirrorBlade"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ReflectOpnsOnIpns(Float64ConformalBlade mirrorBlade)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.OpnsReflectInIpnsSubspace(mirrorBlade.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// Reflect this CGA IPNS Blade on another CGA OPNS Blade
    /// </summary>
    /// <param name="mirrorBlade"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ReflectIpnsOnOpns(Float64ConformalBlade mirrorBlade)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.IpnsReflectInOpnsSubspace(mirrorBlade.MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// Reflect this CGA IPNS Blade on another CGA IPNS Blade
    /// </summary>
    /// <param name="mirrorBlade"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ReflectIpnsOn(Float64ConformalBlade mirrorBlade)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.IpnsReflectInIpnsSubspace(mirrorBlade.MinkowskiSubspaceBase)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Float64ConformalBlade ProjectOn(CanonicalSubspace subspaceBase)
    {
        return new Float64ConformalBlade(
            GeometricSpace, 
            subspaceBase.ProjectSubspace(MinkowskiSubspaceBase)
        );
    }

    /// <summary>
    /// Project this EGA Blade on another EGA Blade
    /// </summary>
    /// <param name="subspace"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ProjectVGaOn(Float64ConformalBlade subspace)
    {
        Debug.Assert(
            IsVGaBlade() &&
            subspace.IsVGaBlade()
        );

        return ProjectOn(subspace.MinkowskiSubspaceBase);
    }

    /// <summary>
    /// Project this PGA Blade on another PGA Blade
    /// </summary>
    /// <param name="subspace"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ProjectPGaOn(Float64ConformalBlade subspace)
    {
        Debug.Assert(
            IsPGaBlade() &&
            subspace.IsPGaBlade()
        );

        return ProjectOn(subspace.MinkowskiSubspaceBase);
    }

    /// <summary>
    /// Project this CGA OPNS Blade on another CGA OPNS Blade
    /// </summary>
    /// <param name="subspace"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ProjectOpnsOn(Float64ConformalBlade subspace)
    {
        return ProjectOn(subspace.MinkowskiSubspaceBase);
    }

    /// <summary>
    /// Project this CGA IPNS Blade on another CGA IPNS Blade
    /// </summary>
    /// <param name="subspace"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ProjectIpnsOn(Float64ConformalBlade subspace)
    {
        return ProjectOn(subspace.MinkowskiSubspaceBase);
    }

    /// <summary>
    /// Project this EGA Point on an IPNS Blade
    /// </summary>
    /// <param name="subspace"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade ProjectVGaPointOnIpns(Float64ConformalBlade subspace)
    {
        Debug.Assert(
            IsVGaBlade()
        );

        return VGaVectorToIpnsPoint().ProjectIpnsOn(subspace);
    }


    /// <summary>
    /// Intersect this EGA Blade with another EGA Blade
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MeetVGa(Float64ConformalBlade blade2)
    {
        Debug.Assert(
            IsVGaBlade() &&
            blade2.IsVGaBlade()
        );

        return blade2.Op(this);
    }

    /// <summary>
    /// Intersect this EGA Blade with two other EGA Blades
    /// </summary>
    /// <param name="blade2"></param>
    /// <param name="blade3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MeetVGa(Float64ConformalBlade blade2, Float64ConformalBlade blade3)
    {
        Debug.Assert(
            IsVGaBlade() &&
            blade2.IsVGaBlade() &&
            blade3.IsVGaBlade()
        );

        return blade3.Op(blade2).Op(this);
    }


    /// <summary>
    /// Intersect this PGA Blade with another PGA Blade
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MeetPGa(Float64ConformalBlade blade2)
    {
        Debug.Assert(
            IsPGaBlade() &&
            blade2.IsPGaBlade()
        );

        return blade2.Op(this);
    }

    /// <summary>
    /// Intersect this PGA Blade with two other PGA Blades
    /// </summary>
    /// <param name="blade2"></param>
    /// <param name="blade3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MeetPGa(Float64ConformalBlade blade2, Float64ConformalBlade blade3)
    {
        Debug.Assert(
            IsPGaBlade() &&
            blade2.IsPGaBlade() &&
            blade3.IsPGaBlade()
        );

        return blade3.Op(blade2).Op(this);
    }


    /// <summary>
    /// Intersect this CGA OPNS Blade with another CGA OPNS Blade
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MeetOpns(Float64ConformalBlade blade2)
    {
        return blade2.CGaDual().Lcp(this);
    }

    /// <summary>
    /// Intersect this CGA OPNS Blade with two other CGA OPNS Blades
    /// </summary>
    /// <param name="blade2"></param>
    /// <param name="blade3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MeetOpns(Float64ConformalBlade blade2, Float64ConformalBlade blade3)
    {
        return MeetOpns(blade2).MeetOpns(blade3);
    }


    /// <summary>
    /// Intersect this CGA IPNS Blade with another CGA IPNS Blade
    /// </summary>
    /// <param name="blade2"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MeetIpns(Float64ConformalBlade blade2)
    {
        return blade2.Op(this);
    }

    /// <summary>
    /// Intersect this CGA IPNS Blade with two other CGA IPNS Blades
    /// </summary>
    /// <param name="blade2"></param>
    /// <param name="blade3"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MeetIpns(Float64ConformalBlade blade2, Float64ConformalBlade blade3)
    {
        return blade3.Op(blade2).Op(this);
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MapUsingMusicalIsomorphism()
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.MapUsingCGaMusicalIsomorphism()
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MapUsing(RealMatrix outerMorphism)
    {
        return new Float64ConformalBlade(
            GeometricSpace,
            MinkowskiSubspaceBase.MapUsing(outerMorphism)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalBlade MapUsing(Float64ConformalVersor versor)
    {
        return versor.MapBlade(MinkowskiSubspaceBase);
    }



}