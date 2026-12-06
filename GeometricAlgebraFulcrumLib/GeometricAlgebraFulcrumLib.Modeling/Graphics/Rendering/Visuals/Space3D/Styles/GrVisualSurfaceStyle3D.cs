namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D.Styles;

public abstract class GrVisualSurfaceStyle3D(
    IGrVisualElementMaterial3D material,
    IGrVisualElementMaterial3D edgeMaterial)
    :
        GrVisualElementStyle3D
{
    public IGrVisualElementMaterial3D Material { get; } = material;

    public IGrVisualElementMaterial3D EdgeMaterial { get; } = edgeMaterial;


    protected GrVisualSurfaceStyle3D(IGrVisualElementMaterial3D material) : this(material, material)
    {
    }
}