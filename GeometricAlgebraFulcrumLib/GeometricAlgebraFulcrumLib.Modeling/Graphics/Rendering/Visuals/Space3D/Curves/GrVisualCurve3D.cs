using GeometricAlgebraFulcrumLib.Modeling.Graphics.Meshes.PointsPath;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Styles;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Curves;

public abstract class GrVisualCurve3D(string name, GrVisualCurveStyle3D style) :
    GrVisualElement3D(name)
{
    public GrVisualCurveStyle3D Style { get; } = style;

    public abstract double ArcLength { get; }


    public abstract IPointsPath3D GetPointsPath(int count);
}