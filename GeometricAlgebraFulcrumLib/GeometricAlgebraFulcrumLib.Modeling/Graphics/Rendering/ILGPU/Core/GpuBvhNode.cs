using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

// BVHNode.cs
[StructLayout(LayoutKind.Sequential)]
public struct GpuBvhNode
{
    public GpuFloat32Vector3 BBoxMin;
    public GpuFloat32Vector3 BBoxMax;
    public int LeftChild;
    public int RightChild;
    public int FirstInstanceIndex;
    public int InstanceCount;
}