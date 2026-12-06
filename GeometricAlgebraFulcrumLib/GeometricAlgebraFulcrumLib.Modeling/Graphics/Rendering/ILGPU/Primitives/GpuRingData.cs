using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

[StructLayout(LayoutKind.Sequential)]
public struct GpuRingData
{
    public float InnerRadius;
    public float OuterRadius;
}