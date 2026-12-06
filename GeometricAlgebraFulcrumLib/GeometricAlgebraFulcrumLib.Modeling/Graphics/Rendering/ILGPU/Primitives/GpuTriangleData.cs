using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

[StructLayout(LayoutKind.Sequential)]
public struct GpuTriangleData
{
    public GpuFloat32Vector3 V0, V1, V2;
    public GpuFloat32Vector3 Normal;
}