using System.Runtime.InteropServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

[StructLayout(LayoutKind.Sequential)]
public struct GpuMaterial()
{
    public GpuFloat32Vector3 Albedo = default;
    public GpuFloat32Vector3 Emission = default;
    public float Roughness = 0;
    public float Metallic = 0;
    public float IOR = 0;
    public int Type = 0;          // 0=diffuse, 1=metallic, 2=dielectric, 3=emissive

    // Texture indices (-1 = no texture)
    public int AlbedoTexIndex = -1;
    public int RoughnessTexIndex = -1;
    public int MetallicTexIndex = -1;
    public int NormalTexIndex = -1;
    public int EmissionTexIndex = -1;

    // UV transform
    public GpuFloat32Vector2 TexOffset = default;
    public GpuFloat32Vector2 TexScale = default;
    public float TexRotation = 0;
}