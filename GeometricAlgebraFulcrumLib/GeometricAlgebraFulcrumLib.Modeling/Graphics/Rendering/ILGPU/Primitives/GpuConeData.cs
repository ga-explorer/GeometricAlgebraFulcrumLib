using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives
{
    [StructLayout(LayoutKind.Sequential)]
    public struct GpuConeData
    {
        public float Radius;
        public float HalfHeight;
    }
}