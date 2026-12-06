using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Values;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Styles;

public class GrKonvaShapeStrokeColor(GrKonvaShapeStyle parentStyle) :
    GrKonvaShapeStroke(parentStyle)
{
    public GrKonvaJsColorValue? Color
    {
        get => ParentStyle.GetAttributeValueOrNull<GrKonvaJsColorValue>("Stroke");
        set => ParentStyle.SetAttributeValue("Stroke", value);
    }
}