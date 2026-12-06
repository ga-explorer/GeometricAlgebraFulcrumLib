using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Styles;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Filters;

public class GrKonvaFilterInvert(GrKonvaShapeStyle parentStyle) :
    GrKonvaFilter(parentStyle)
{
    public override string FilterName 
        => "Invert";
}