using System.Runtime.CompilerServices;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;
using ILGPU;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

public static class GpuTextureSampler
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float ApplyTexMode(float value, int mode)
    {
        if (mode == 0) // Wrap (Repeat)
        {
            return value - GpuFloat32.Floor(value);
        }

        if (mode == 2) // Mirror
        {
            float f = GpuFloat32.Floor(value);
            float d = value - f;
            return ((int)f % 2 != 0) ? (1.0f - d) : d;
        }

        // Clamp (mode == 1)
        return GpuFloat32.Max(0.0f, GpuFloat32.Min(0.9999f, value));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuFloat32Vector3 SampleTexture(
        ArrayView<byte> atlas,
        ArrayView<GpuTextureData> infos,
        int texIndex,
        GpuFloat32Vector2 uv)
    {
        if (texIndex < 0 || texIndex >= infos.Length)
            return new GpuFloat32Vector3(1.0f); 

        GpuTextureData info = infos[texIndex];

        // Apply UV scale and wrapping transformation modes
        float u = ApplyTexMode(uv.X * info.TexScaleX, info.TexMode);
        float v = ApplyTexMode(uv.Y * info.TexScaleY, info.TexMode);

        float fx = u * (info.Width - 1);
        float fy = v * (info.Height - 1);
        int x0 = (int)fx;
        int y0 = (int)fy;
        int x1 = GpuInt32.Min(x0 + 1, info.Width - 1);
        int y1 = GpuInt32.Min(y0 + 1, info.Height - 1);

        float sx = fx - x0;
        float sy = fy - y0;

        GpuFloat32Vector3 c00 = ReadPixel(atlas, info, x0, y0);
        GpuFloat32Vector3 c10 = ReadPixel(atlas, info, x1, y0);
        GpuFloat32Vector3 c01 = ReadPixel(atlas, info, x0, y1);
        GpuFloat32Vector3 c11 = ReadPixel(atlas, info, x1, y1);

        GpuFloat32Vector3 c0 = c00 * (1.0f - sx) + c10 * sx;
        GpuFloat32Vector3 c1 = c01 * (1.0f - sx) + c11 * sx;
        return c0 * (1.0f - sy) + c1 * sy;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static GpuFloat32Vector3 ReadPixel(
        ArrayView<byte> atlas, 
        GpuTextureData info, 
        int x, 
        int y)
    {
        int pixelSize = info.Channels;
        int idx = info.DataOffset + (y * info.Width + x) * pixelSize;

        if (pixelSize == 1)
        {
            float g = atlas[idx] / 255.0f;
            return new GpuFloat32Vector3(g);
        }

        if (pixelSize == 3 || pixelSize == 4)
        {
            float r = atlas[idx] / 255.0f;
            float g = atlas[idx + 1] / 255.0f;
            float b = atlas[idx + 2] / 255.0f;
            return new GpuFloat32Vector3(r, g, b);
        }
        return new GpuFloat32Vector3(1.0f);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float SampleTextureSingle(
        ArrayView<byte> atlas,
        ArrayView<GpuTextureData> infos,
        int texIndex,
        GpuFloat32Vector2 uv)
    {
        if (texIndex < 0 || texIndex >= infos.Length)
            return 1.0f;

        GpuTextureData info = infos[texIndex];
        float u = ApplyTexMode(uv.X * info.TexScaleX, info.TexMode);
        float v = ApplyTexMode(uv.Y * info.TexScaleY, info.TexMode);

        int x = (int)(u * (info.Width - 1));
        int y = (int)(v * (info.Height - 1));
        int idx = info.DataOffset + (y * info.Width + x) * info.Channels;
        return atlas[idx] / 255.0f;
    }
}