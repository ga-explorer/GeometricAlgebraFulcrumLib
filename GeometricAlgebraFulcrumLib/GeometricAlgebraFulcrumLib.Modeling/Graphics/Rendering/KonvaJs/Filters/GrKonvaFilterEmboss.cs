using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Styles;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Values;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Filters;

public class GrKonvaFilterEmboss(GrKonvaShapeStyle parentStyle) :
    GrKonvaFilter(parentStyle)
{
    public override string FilterName 
        => "Emboss";

    
    public GrKonvaJsBooleanValue? Blend
    {
        get => ParentStyle.GetAttributeValueOrNull<GrKonvaJsBooleanValue>("EmbossBlend");
        set => ParentStyle.SetAttributeValue("EmbossBlend", value);
    }

    public GrKonvaJsFloat32Value? Strength
    {
        get => ParentStyle.GetAttributeValueOrNull<GrKonvaJsFloat32Value>("EmbossStrength");
        set => ParentStyle.SetAttributeValue("EmbossStrength", value);
    }
        
    public GrKonvaJsFloat32Value? WhiteLevel
    {
        get => ParentStyle.GetAttributeValueOrNull<GrKonvaJsFloat32Value>("EmbossWhiteLevel");
        set => ParentStyle.SetAttributeValue("EmbossWhiteLevel", value);
    }
        
    public GrKonvaJsEmbossDirectionValue? Direction
    {
        get => ParentStyle.GetAttributeValueOrNull<GrKonvaJsEmbossDirectionValue>("EmbossDirection");
        set => ParentStyle.SetAttributeValue("EmbossDirection", value);
    }
}