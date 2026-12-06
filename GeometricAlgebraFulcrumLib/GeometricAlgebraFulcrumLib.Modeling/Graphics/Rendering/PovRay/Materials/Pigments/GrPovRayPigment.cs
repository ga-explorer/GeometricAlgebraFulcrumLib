using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.PovRay.Values;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.PovRay.Materials.Pigments;

public abstract class GrPovRayPigment(string basePigmentName) :
    IGrPovRayPigment
{
    public string BasePigmentName { get; } = basePigmentName;

    public GrPovRayColorValue? QuickColor { get; set; }


    public virtual bool IsEmptyCodeElement()
    {
        return false;
    }

    public abstract string GetPovRayCode();

    public override string ToString()
    {
        return GetPovRayCode();
    }
}