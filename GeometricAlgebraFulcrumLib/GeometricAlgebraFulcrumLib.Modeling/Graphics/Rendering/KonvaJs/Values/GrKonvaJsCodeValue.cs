using GeometricAlgebraFulcrumLib.Utilities.Structures.AttributeSet;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.KonvaJs.Values;

public class GrKonvaJsCodeValue(string valueText) :
    SparseCodeAttributeValue(valueText)
{
    public static implicit operator GrKonvaJsCodeValue(string valueText)
    {
        return new GrKonvaJsCodeValue(valueText);
    }


    public override bool IsEmpty 
        => string.IsNullOrEmpty(ValueText);

    public override string GetAttributeValueCode()
    {
        return ValueText;
    }
}