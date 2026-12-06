using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Styles;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Surfaces;

public abstract class GrVisualSurface3D(string name) :
    GrVisualElement3D(name)
{
    public GrVisualSurfaceStyle3D Style { get; init; }
}