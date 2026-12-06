using SixLabors.ImageSharp;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Styles;

public abstract class GrVisualCurveThinLineStyle3D(Color color) :
    GrVisualCurveStyle3D
{
    public Color Color { get; } = color;
}