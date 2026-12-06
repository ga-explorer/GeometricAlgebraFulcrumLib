using GeometricAlgebraFulcrumLib.Algebra.Scalars.Float64;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Visuals.Space3D;

public abstract class GrVisualElement3D(string name) :
    IGrVisualElement3D
{
    public string Name { get; } = name;


    public double Visibility
    {
        get;
        set
        {
            if (!value.IsValid())
                throw new ArgumentException(nameof(value));

            field = value.Clamp(0d, 1d);
        }
    } = 1d;


    public abstract bool IsValid();
}