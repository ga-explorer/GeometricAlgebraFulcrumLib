using GeometricAlgebraFulcrumLib.Utilities.Structures.AttributeSet;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Values;

public class GrBabylonJsCodeValue(string valueText) :
    SparseCodeAttributeValue(valueText)
{
    public static implicit operator GrBabylonJsCodeValue(string valueText)
    {
        return new GrBabylonJsCodeValue(valueText);
    }


    public override bool IsEmpty 
        => string.IsNullOrEmpty(ValueText);

    public override string GetAttributeValueCode()
    {
        return ValueText;
    }
}