using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

[StructLayout(LayoutKind.Sequential)]
public struct GpuLight
{
    public GpuFloat32Vector3 Position;
    public GpuFloat32Vector3 Color;
    public float Intensity;
    public int Type; // 0=point, 1=directional
    public GpuFloat32Vector3 Direction;
}