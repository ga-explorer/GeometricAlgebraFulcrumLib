using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Accelerators.Trees.Space2D;

public readonly struct Ray2D(Vector2 origin, Vector2 dir)
{
    public Vector2 Origin { get; } = origin;
    public Vector2 Direction { get; } = Vector2.Normalize(dir); // normalized
}