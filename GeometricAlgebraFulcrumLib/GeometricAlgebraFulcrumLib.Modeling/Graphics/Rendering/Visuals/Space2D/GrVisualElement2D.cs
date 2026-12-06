namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space2D;

public abstract class GrVisualElement2D(string name) :
    IGrVisualElement2D
{
    public string Name { get; } = name;


    public abstract bool IsValid();
}