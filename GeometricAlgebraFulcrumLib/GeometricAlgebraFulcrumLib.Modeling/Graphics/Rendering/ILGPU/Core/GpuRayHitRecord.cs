using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

[StructLayout(LayoutKind.Sequential)]
public struct GpuRayHitRecord
{
    public GpuFloat32Vector3 Point;
    public GpuFloat32Vector3 Normal;
    public float T;
    public int DidHit;
    public int MaterialIndex;
    public int IsFrontFace;
    public GpuFloat32Vector2 Uv;
    

    public void SetFaceNormal(GpuRay ray, GpuFloat32Vector3 outwardNormal)
    {
        IsFrontFace = GpuFloat32Vector3.Dot(ray.Direction, outwardNormal) < 0 ? -1 : 0;
        Normal = IsFrontFace != 0 ? outwardNormal : -outwardNormal;
    }
}