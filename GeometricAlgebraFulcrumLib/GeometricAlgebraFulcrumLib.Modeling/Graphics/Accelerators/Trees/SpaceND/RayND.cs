namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Accelerators.Trees.SpaceND;

public readonly struct RayND(float[] origin, float[] direction)
{
    public readonly float[] Origin = origin;
    public readonly float[] Direction = direction;
    public int Dimensions => Origin.Length;
}