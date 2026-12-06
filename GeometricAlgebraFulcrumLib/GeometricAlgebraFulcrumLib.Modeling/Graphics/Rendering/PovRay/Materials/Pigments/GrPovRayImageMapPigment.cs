using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.PovRay.Values;
using GeometricAlgebraFulcrumLib.Utilities.Text.Text.Linear;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.PovRay.Materials.Pigments;

public sealed class GrPovRayImageMapPigment(
    string bitmapFileName,
    GrPovRayImageMapBitmapType bitmapType = GrPovRayImageMapBitmapType.Undefined)
    :
        GrPovRayTransformablePigment(string.Empty)
{
    public string BitmapFileName { get; } = bitmapFileName;

    public GrPovRayImageMapBitmapType BitmapType { get; } = bitmapType;

    public GrPovRayFloat32Value? Gamma { get; set; }

    public GrPovRayBooleanValue? PreMultiplied { get; set; }

    public GrPovRayImageMapPigmentProperties Properties { get; private set; }
        = new GrPovRayImageMapPigmentProperties();


    public GrPovRayImageMapPigment SetProperties(GrPovRayImageMapPigmentProperties properties)
    {
        Properties = new GrPovRayImageMapPigmentProperties(properties);

        return this;
    }

    public override bool IsEmptyCodeElement()
    {
        return false;
    }

    public override string GetPovRayCode()
    {
        var composer = new LinearTextComposer()
            .AppendLine("pigment {")
            .IncreaseIndentation()
            .AppendLineAtNewLine("image_map {")
            .IncreaseIndentation()
            .AppendAtNewLine(BitmapType.GetPovRayCode() + " \"" + BitmapFileName + "\" ");
        
        if (Gamma is not null)
            composer.Append("gamma " + Gamma.GetPovRayCode() + " ");

        if (PreMultiplied is not null)
            composer.Append("premultiplied " + PreMultiplied.GetPovRayCode());

        if (!Properties.IsEmptyCodeElement())
            composer.AppendAtNewLine(Properties.GetPovRayCode());

        composer
            .DecreaseIndentation()
            .AppendAtNewLine("}");

        if (QuickColor is not null)
            composer.AppendAtNewLine("quick_" + QuickColor.GetPovRayCode());

        if (!Transform.IsNearIdentity())
            composer.AppendAtNewLine(Transform.GetPovRayMatrixCode());

        composer
            .DecreaseIndentation()
            .AppendAtNewLine("}");

        return composer.ToString();
    }
}