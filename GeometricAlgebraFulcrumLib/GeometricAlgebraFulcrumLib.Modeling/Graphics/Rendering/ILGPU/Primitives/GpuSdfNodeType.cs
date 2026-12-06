namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

public enum GpuSdfNodeType : byte
{
    Sphere,
    Box,
    RoundedBox,
    Plane,
    Cylinder,
    Torus,
    Cone,
    Union,
    Intersection,
    Subtraction
}