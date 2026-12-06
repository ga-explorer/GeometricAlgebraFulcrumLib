using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Styles;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Values;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Filters;

public class GrKonvaFilterNoise(GrKonvaShapeStyle parentStyle) :
    GrKonvaFilter(parentStyle)
{
    public override string FilterName 
        => "Noise";

    
    public GrKonvaJsFloat32Value? Noise
    {
        get => ParentStyle.GetAttributeValueOrNull<GrKonvaJsFloat32Value>("Noise");
        init => ParentStyle.SetAttributeValue("Noise", value);
    }
}