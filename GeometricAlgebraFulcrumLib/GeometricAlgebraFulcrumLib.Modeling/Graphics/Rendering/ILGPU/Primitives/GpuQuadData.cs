using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

[StructLayout(LayoutKind.Sequential)]
public struct GpuQuadData
{
    public GpuFloat32Vector2 HalfExtents; // Extends along the X and Z axes
}