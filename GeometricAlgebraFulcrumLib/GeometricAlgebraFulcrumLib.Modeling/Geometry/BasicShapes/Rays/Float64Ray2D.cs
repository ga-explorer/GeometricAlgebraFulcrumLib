using System.Diagnostics;
using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;
using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;
using GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Rays;

public readonly record struct Float64Ray2D : 
    IFloat64Ray<LinFloat64Vector2D>
{
    public static Float64Ray2D Create(double originX, double originY, double directionX, double directionY, bool normalizeDirection = false)
    {
        if (normalizeDirection)
        {
            var d = Math.Sqrt(
                directionX * directionX + 
                directionY * directionY
            );

            if (!d.IsNearZero())
            {
                directionX /= d;
                directionY /= d;
            }
        }

        return new Float64Ray2D(
            LinFloat64Vector2D.Create(originX, originY), 
            LinFloat64Vector2D.Create(directionX, directionY)
        );
    }

    public static Float64Ray2D Create(LinFloat64Vector2D origin, LinFloat64Vector2D direction, bool normalizeDirection = false)
    {
        if (normalizeDirection)
        {
            var d = direction.L2Norm();

            if (!d.IsNearZero())
                return new Float64Ray2D(origin, direction.VectorDivide(d));
        }

        return new Float64Ray2D(origin, direction);
    }


    public LinFloat64Vector2D Origin { get; }

    public LinFloat64Vector2D Direction { get; }


    private Float64Ray2D(LinFloat64Vector2D origin, LinFloat64Vector2D direction)
    {
        Origin = origin;
        Direction = direction;

        Debug.Assert(IsValid());
    }

    public void Deconstruct(out LinFloat64Vector2D origin, out LinFloat64Vector2D direction)
    {
        origin = Origin;
        direction = Direction;
    }


    public bool IsValid()
    {
        return Origin.IsValid() && Direction.IsValid();
    }

    public LinFloat64Vector2D PointAt(double t)
    {
        return Origin + t * Direction;
    }
    
    public Float64LineSegment2D ToLineSegment(double t)
    {
        return Float64LineSegment2D.Create(Origin, PointAt(t));
    }
}