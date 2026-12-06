using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core
{
    [StructLayout(LayoutKind.Sequential)]
    public struct GpuTextureData
    {
        public int Width;
        public int Height;
        public int Channels;      // 1=grey, 3=RGB, 4=RGBA
        public int DataOffset;    // Offset into global texture atlas buffer
        public float TexScaleX;   // UV repeat scale
        public float TexScaleY;
        public int TexMode;       // 0=wrap, 1=clamp, 2=mirror
    }
}