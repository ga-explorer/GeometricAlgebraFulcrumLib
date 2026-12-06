namespace GeometricAlgebraFulcrumLib.Modeling.Geometry.Conformal.Float64.Visualizer;

public sealed record Float64ConformalVisualizerDirectionStyle :
    Float64ConformalVisualizerElementStyle
{
    internal Float64ConformalVisualizerDirectionStyle(Float64ConformalVisualizer visualizer, double thickness, bool drawPosition = true, double directionRadius = 1, double normalDirectionRadius = 1, double auxGeometryColorAlpha = 0.5)
        : base(visualizer, thickness, drawPosition, directionRadius, normalDirectionRadius, auxGeometryColorAlpha)
    {
    }


    public Float64ConformalVisualizer SetStyle(double thickness, bool drawPosition = true, double directionRadius = 1, double normalDirectionRadius = 1, double auxGeometryColorAlpha = 0.5)
    {
        DrawPosition = drawPosition;
        Thickness = thickness;
        DirectionRadius = directionRadius;
        AttitudeNormalRadius = normalDirectionRadius;
        AuxGeometryColorAlpha = auxGeometryColorAlpha;

        return ConformalVisualizer;
    }
}