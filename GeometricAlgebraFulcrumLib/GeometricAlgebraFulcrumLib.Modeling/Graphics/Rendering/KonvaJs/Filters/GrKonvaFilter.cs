using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Styles;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Filters;

public abstract class GrKonvaFilter(GrKonvaShapeStyle parentStyle) :
    GrKonvaShapeSubStyle(parentStyle)
{
    public abstract string FilterName { get; }
}