using GeometricAlgebraFulcrumLib.Modeling.Graphics.SdfGeometry;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.SdfShapes.RayMarching;

public sealed class RayMarchingShape3D(ISdfGeometry3D surface)
{
    public ISdfGeometry3D Surface { get; } = surface;

    public RayMarchingMaterial Material { get; }
        = new RayMarchingMaterial();
}