using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

[StructLayout(LayoutKind.Sequential)]
public struct GpuBoxData
{
    public GpuFloat32Vector3 HalfExtents;
}