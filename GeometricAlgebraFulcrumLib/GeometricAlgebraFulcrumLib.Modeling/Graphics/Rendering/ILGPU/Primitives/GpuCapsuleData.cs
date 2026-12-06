using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

[StructLayout(LayoutKind.Sequential)]
public struct GpuCapsuleData
{
    public float Radius;
    public float HalfHeight; // Distance from the origin to the center of the sphere caps
}