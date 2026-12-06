using GeometricAlgebraFulcrumLib.Modeling.Graphics.Meshes.PointsPath;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space2D.Styles;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space2D.Curves;

public abstract class GrVisualCurve2D(string name, IGrVisualCurveStyle2D style) :
    GrVisualElement2D(name)
{
    public IGrVisualCurveStyle2D Style { get; } = style;

    public abstract int PathPointCount { get; }

    public abstract double Length { get; }


    public abstract IPointsPath2D GetPositionsPath();
}