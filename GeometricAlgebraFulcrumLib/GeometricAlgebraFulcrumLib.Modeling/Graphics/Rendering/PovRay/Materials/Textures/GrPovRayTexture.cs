using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space3D;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.PovRay.Materials.Textures;

public abstract class GrPovRayTexture(string identifier) :
    IGrPovRayTexture
{
    public string BaseElementIdentifier { get; } = identifier;

    public Float64InvertibleAffineMap3D AffineMap { get; } 
        = Float64InvertibleAffineMap3D.Create();

    public IFloat64AffineMap3D Transform 
        => AffineMap;

    //public GrPovRayTransformList Transforms { get; } 
    //    = new GrPovRayTransformList();


    public abstract bool IsEmptyCodeElement();
    
    public abstract string GetPovRayCode(bool isInterior);

    public string GetPovRayCode()
    {
        return GetPovRayCode(false);
    }

    public override string ToString()
    {
        return GetPovRayCode();
    }
}