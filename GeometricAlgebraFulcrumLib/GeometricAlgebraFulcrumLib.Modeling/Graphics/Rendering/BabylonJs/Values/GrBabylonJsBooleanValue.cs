using GeometricAlgebraFulcrumLib.Utilities.Structures.AttributeSet;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.BabylonJs.Values;

public sealed class GrBabylonJsBooleanValue :
    SparseCodeAttributeValue<bool>
{
    public static GrBabylonJsBooleanValue True { get; } = new GrBabylonJsBooleanValue(true);
    
    public static GrBabylonJsBooleanValue False { get; } = new GrBabylonJsBooleanValue(false);
    
    
    public static implicit operator GrBabylonJsBooleanValue(string valueText)
    {
        return new GrBabylonJsBooleanValue(valueText);
    }

    public static implicit operator GrBabylonJsBooleanValue(bool value)
    {
        return new GrBabylonJsBooleanValue(value);
    }


    private GrBabylonJsBooleanValue(string valueText)
        : base(valueText)
    {
    }

    private GrBabylonJsBooleanValue(bool value)
        : base(value)
    {
    }


    public override string GetAttributeValueCode()
    {
        return string.IsNullOrEmpty(ValueText) 
            ? Value.GetBabylonJsCode() 
            : ValueText;
    }
}