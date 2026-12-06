using GeometricAlgebraFulcrumLib.Algebra.LinearAlgebra.Float64.Vectors.Space2D;

namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.BasicShapes.Lines.Space2D.Float64;

public sealed class Float64Line2D(double originX, double originY, double directionX, double directionY)
    :
        IFloat64Line2D
{
    public static Float64Line2D Create(double originX, double originY, double directionX, double directionY)
    {
        return new Float64Line2D(
            originX,
            originY,
            directionX,
            directionY
        );
    }

    public static Float64Line2D Create(ILinFloat64Vector2D point, ILinFloat64Vector2D vector)
    {
        return new Float64Line2D(
            point.X,
            point.Y,
            vector.X,
            vector.Y
        );
    }


    public double OriginX { get; } = originX;

    public double OriginY { get; } = originY;


    public double DirectionX { get; } = directionX;

    public double DirectionY { get; } = directionY;


    public bool IsValid()
    {
        return !double.IsNaN(OriginX) &&
               !double.IsNaN(OriginY) &&
               !double.IsNaN(DirectionX) &&
               !double.IsNaN(DirectionY);
    }


    public Float64Line2D ToLine()
    {
        return this;
    }
}