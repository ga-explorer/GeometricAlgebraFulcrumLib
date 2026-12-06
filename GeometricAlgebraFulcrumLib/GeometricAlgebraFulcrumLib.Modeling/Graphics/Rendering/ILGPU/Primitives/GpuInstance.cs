using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

[StructLayout(LayoutKind.Sequential)]
public struct GpuInstance
{
    public GpuPrimitiveType Type;
    public int PrimitiveIndex;
    public int MaterialIndex; // -1 means use primitive's own material (not used here)
    public GpuMatrix4X4 Transform;
    public GpuMatrix4X4 InverseTransform;
}