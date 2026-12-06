using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

[StructLayout(LayoutKind.Sequential)]
public struct GpuRay(GpuFloat32Vector3 origin, GpuFloat32Vector3 direction)
{
    public GpuFloat32Vector3 Origin = origin;
    
    // No automatic normalization to preserve non-uniform scaling in local space
    public GpuFloat32Vector3 Direction = direction;
    
    public GpuFloat32Vector3 At(float t) => Origin + Direction * t;
}