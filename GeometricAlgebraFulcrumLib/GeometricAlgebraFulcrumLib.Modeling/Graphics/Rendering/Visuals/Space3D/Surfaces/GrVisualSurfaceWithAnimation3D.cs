using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Animations;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Styles;
using GeometricAlgebraFulcrumLib.Modeling.Signals;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Surfaces;

public abstract class GrVisualSurfaceWithAnimation3D(
    string name,
    GrVisualSurfaceStyle3D style,
    Float64SamplingSpecs samplingSpecs)
    :
        GrVisualElementWithAnimation3D(name, samplingSpecs)
{
    public GrVisualSurfaceStyle3D Style { get; } = style;
}