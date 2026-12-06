using GeometricAlgebraFulcrumLib.Modeling.Geometry.AffineMaps.Space3D;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.PovRay.Materials.Pigments;

public abstract class GrPovRayTransformablePigment(string basePigmentName) :
    GrPovRayPigment(basePigmentName),
    IGrPovRayTransformableCodeElement
{
    public Float64InvertibleAffineMap3D AffineMap { get; } 
        = Float64InvertibleAffineMap3D.Create();

    public IFloat64AffineMap3D Transform 
        => AffineMap;

    //public GrPovRayTransformList Transforms { get; }
    //    = new GrPovRayTransformList();
}