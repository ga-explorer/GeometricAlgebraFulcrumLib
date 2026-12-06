using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space3D;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.SpaceND;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Numerical.QuadraticSpaces.Subspaces;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Blades;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Elements;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Extensions;
using MathNet.Numerics.LinearAlgebra;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64;

using RealVector = Vector<double>;

public partial class Float64ConformalSpace
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(double centerX, double centerY)
    {
        return new Float64ConformalRound(
            this,
            1,
            0,
            Encode.VGa.Vector(centerX, centerY),
            Encode.Scalar(1)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(double centerX, double centerY, double centerZ)
    {
        return new Float64ConformalRound(
            this,
            1,
            0,
            Encode.VGa.Vector(centerX, centerY, centerZ),
            Encode.Scalar(1)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(params double[] center)
    {
        return new Float64ConformalRound(
            this,
            1,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(LinFloat64Vector2D center)
    {
        return new Float64ConformalRound(
            this,
            1,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(LinFloat64Vector3D center)
    {
        return new Float64ConformalRound(
            this,
            1,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(LinFloat64Vector center)
    {
        return new Float64ConformalRound(
            this,
            1,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(LinFloat64Vector3D center, double direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(double weight, LinFloat64Vector2D center)
    {
        return new Float64ConformalRound(
            this,
            weight,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(double weight, LinFloat64Vector3D center)
    {
        return new Float64ConformalRound(
            this,
            weight,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(double weight, LinFloat64Vector center)
    {
        return new Float64ConformalRound(
            this,
            weight,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPoint(double weight, LinFloat64Vector3D center, double direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            0,
            Encode.VGa.Vector(center),
            Encode.Scalar(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double radiusSquared, double[] center, double[] direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double radiusSquared, LinFloat64Vector2D center, LinFloat64Vector2D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double radiusSquared, LinFloat64Vector3D center, LinFloat64Vector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double radiusSquared, LinFloat64Vector center, LinFloat64Vector direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double radiusSquared, RealVector center, RealVector direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double radiusSquared, EuclideanSubspace center, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double weight, double radiusSquared, double[] center, double[] direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double weight, double radiusSquared, LinFloat64Vector2D center, LinFloat64Vector2D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double weight, double radiusSquared, LinFloat64Vector3D center, LinFloat64Vector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double weight, double radiusSquared, LinFloat64Vector center, LinFloat64Vector direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundPointPair(double weight, double radiusSquared, EuclideanSubspace center, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Vector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle2D(double radiusSquared, double centerX, double centerY)
    {
        ValidateIs4D();

        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(centerX, centerY),
            Encode.VGa.Bivector(1)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle2D(double radiusSquared, double[] center)
    {
        ValidateIs4D();
        center.ValidateLength(2); 

        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double radiusSquared, LinFloat64Vector2D center)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double radiusSquared, LinFloat64Vector2D center, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle2D(double weight, double radiusSquared, double centerX, double centerY)
    {
        ValidateIs4D();

        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(centerX, centerY),
            Encode.VGa.Bivector(1)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle2D(double weight, double radiusSquared, double[] center)
    {
        ValidateIs4D();
        center.ValidateLength(2); 

        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double weight, double radiusSquared, LinFloat64Vector3D center, LinFloat64Vector3D normalDirection)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(normalDirection.NormalToUnitDirection3D())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double weight, double radiusSquared, LinFloat64Vector2D center)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double weight, double radiusSquared, LinFloat64Vector2D center, LinFloat64Bivector2D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle3D(double radiusSquared, double[] center, double[] normalDirection)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(normalDirection.ToLinVector3D().NormalToUnitDirection3D())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double radiusSquared, LinFloat64Vector3D center, LinFloat64Vector3D normalDirection)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(normalDirection.NormalToUnitDirection3D())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double radiusSquared, LinFloat64Vector3D center, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double radiusSquared, EuclideanSubspace center, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle3D(double weight, double radiusSquared, double[] center, double[] normalDirection)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(normalDirection.ToLinVector3D().NormalToUnitDirection3D())
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double weight, double radiusSquared, LinFloat64Vector3D center, LinFloat64Bivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundCircle(double weight, double radiusSquared, EuclideanSubspace center, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Bivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundSphere3D(double radiusSquared, double[] center)
    {
        center.ValidateLength(3); 

        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Trivector(1)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundSphere3D(double radiusSquared, double centerX, double centerY, double centerZ)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(centerX, centerY, centerZ),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundSphere(double radiusSquared, LinFloat64Vector3D center)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundSphere(double radiusSquared, LinFloat64Vector3D center, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Trivector(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundSphere3D(double weight, double radiusSquared, double[] center)
    {
        center.ValidateLength(3); 

        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Trivector(1)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundSphere3D(double weight, double radiusSquared, double centerX, double centerY, double centerZ)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(centerX, centerY, centerZ),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundSphere(double weight, double radiusSquared, LinFloat64Vector3D center)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Trivector(1)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundSphere(double weight, double radiusSquared, LinFloat64Vector3D center, LinFloat64Trivector3D direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Trivector(direction)
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound Round(double radiusSquared, EuclideanSubspace center, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound Round(double radiusSquared, Float64ConformalBlade center, Float64ConformalBlade direction)
    {
        return new Float64ConformalRound(
            this,
            1,
            radiusSquared,
            center,
            direction
        );
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound Round(double weight, double radiusSquared, EuclideanSubspace center, EuclideanSubspace direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound Round(double weight, double radiusSquared, Float64ConformalBlade center, Float64ConformalBlade direction)
    {
        return new Float64ConformalRound(
            this,
            weight,
            radiusSquared,
            center,
            direction
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromRowVectors(double radiusSquared, double[] center, double[,] directionVectors)
    {
        var direction = 
            EuclideanSpaceBase.SubspaceFromRows(directionVectors);

        return Round(
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromColumnVectors(double radiusSquared, double[] center, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors);

        return Round(
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double radiusSquared, LinFloat64Vector2D center, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Round(
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double radiusSquared, LinFloat64Vector3D center, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Round(
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double radiusSquared, LinFloat64Vector center, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Round(
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double radiusSquared, EuclideanSubspace center, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return Round(
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double radiusSquared, EuclideanSubspace center, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return Round(
            1,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromRowVectors(double weight, double radiusSquared, double[] center, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromRows(directionVectors);

        return Round(
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromColumnVectors(double weight, double radiusSquared, double[] center, double[,] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.SubspaceFromColumns(directionVectors);

        return Round(
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double weight, double radiusSquared, LinFloat64Vector2D center, params LinFloat64Vector2D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Round(
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double weight, double radiusSquared, LinFloat64Vector3D center, params LinFloat64Vector3D[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Round(
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double weight, double radiusSquared, LinFloat64Vector center, params LinFloat64Vector[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToMathNetVector()));

        return Round(
            weight,
            radiusSquared,
            Encode.VGa.Vector(center),
            Encode.VGa.Blade(direction)
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double weight, double radiusSquared, EuclideanSubspace center, params EuclideanSubspace[] directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return Round(
            weight,
            radiusSquared,
            center,
            direction
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromVectors(double weight, double radiusSquared, EuclideanSubspace center, IEnumerable<EuclideanSubspace> directionVectors)
    {
        var direction =
            EuclideanSpaceBase.Subspace(directionVectors.Select(v => v.ToVector()));

        return Round(
            weight,
            radiusSquared,
            center,
            direction
        );
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromRowPoints(double[,] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints
                .RowsToMathNetVectors()
                .Select(p => Encode.IpnsRound.PointAsVector(p))
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromColumnPoints(double[,] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints
                .ColumnsToMathNetVectors()
                .Select(p => Encode.IpnsRound.PointAsVector(p))
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(params LinFloat64Vector2D[] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => Encode.IpnsRound.PointAsVector(p))
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(params LinFloat64Vector3D[] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => Encode.IpnsRound.PointAsVector(p))
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(params LinFloat64Vector[] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => Encode.IpnsRound.PointAsVector(p))
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(params EuclideanSubspace[] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => 
                Encode.IpnsRound.PointAsVector(p.ToVector())
            )
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(IEnumerable<EuclideanSubspace> egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => 
                Encode.IpnsRound.PointAsVector(p.ToVector())
            )
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromRowPoints(double weight, double[,] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints
                .RowsToMathNetVectors()
                .Select(p => Encode.IpnsRound.PointAsVector(p)), 
            weight
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromColumnPoints(double weight, double[,] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints
                .ColumnsToMathNetVectors()
                .Select(p => Encode.IpnsRound.PointAsVector(p)),
            weight
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(double weight, params LinFloat64Vector2D[] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => Encode.IpnsRound.PointAsVector(p)),
            weight
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(double weight, params LinFloat64Vector3D[] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => Encode.IpnsRound.PointAsVector(p)),
            weight
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(double weight, params LinFloat64Vector[] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => Encode.IpnsRound.PointAsVector(p)),
            weight
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(double weight, params EuclideanSubspace[] egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => Encode.IpnsRound.PointAsVector(p.ToVector())),
            weight
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Float64ConformalRound RoundFromPoints(double weight, IEnumerable<EuclideanSubspace> egaPoints)
    {
        return BaseSpaceBase.Subspace(
            egaPoints.Select(p => Encode.IpnsRound.PointAsVector(p.ToVector())),
            weight
        ).ToConformalBlade(this).DecodeOpnsRound.Round();
    }

}