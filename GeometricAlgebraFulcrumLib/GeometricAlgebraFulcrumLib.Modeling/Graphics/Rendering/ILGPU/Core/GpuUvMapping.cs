using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

public static class GpuUvMapping
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector2 GetSphereUv(GpuFloat32Vector3 p)
    {
        // p is assumed to be on unit sphere surface
        float theta = GpuFloat32.ArcCos(GpuFloat32.Max(-1.0f, GpuFloat32.Min(1.0f, -p.Y)));
        float phi = GpuFloat32.ArcTan(-p.Z, p.X) + 3.14159265f;
        return new GpuFloat32Vector2(
            phi / (2.0f * 3.14159265f),
            theta / 3.14159265f
        );
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector2 GetPlanarUv(GpuFloat32Vector3 p, int axis)
    {
        // axis: 0=YZ plane (X normal), 1=XZ plane (Y normal), 2=XY plane (Z normal)
        if (axis == 0) return new GpuFloat32Vector2(p.Y, p.Z);
        if (axis == 1) return new GpuFloat32Vector2(p.X, p.Z);
        return new GpuFloat32Vector2(p.X, p.Y);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector2 GetBoxUv(GpuFloat32Vector3 p, GpuFloat32Vector3 normal, GpuFloat32Vector3 halfExtents)
    {
        float absNx = GpuFloat32.Abs(normal.X);
        float absNy = GpuFloat32.Abs(normal.Y);
        float absNz = GpuFloat32.Abs(normal.Z);

        // Normalize UVs relative to Extents
        if (absNx > absNy && absNx > absNz)
            return new GpuFloat32Vector2(p.Y / halfExtents.Y, p.Z / halfExtents.Z) * 0.5f + new GpuFloat32Vector2(0.5f);
        
        if (absNy > absNz)
            return new GpuFloat32Vector2(p.X / halfExtents.X, p.Z / halfExtents.Z) * 0.5f + new GpuFloat32Vector2(0.5f);
        
        return new GpuFloat32Vector2(p.X / halfExtents.X, p.Y / halfExtents.Y) * 0.5f + new GpuFloat32Vector2(0.5f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector2 GetCylinderUv(GpuFloat32Vector3 p, float halfHeight)
    {
        float theta = GpuFloat32.ArcTan(p.Z, p.X);
        float u = (theta + 3.14159265f) / (2.0f * 3.14159265f);
        float v = (p.Y + halfHeight) / (2.0f * halfHeight);
        return new GpuFloat32Vector2(u, v);
    }
}