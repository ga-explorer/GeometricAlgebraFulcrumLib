using System.Runtime.InteropServices;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives
{
    [StructLayout(LayoutKind.Sequential)]
    public struct GpuSdfNode
    {
        public GpuSdfNodeType Type;
        public int Left;
        public int Right;
        public float Param1, Param2, Param3, Param4;
        public int InstructionCount; // Tells the GPU how many instructions to read
    }
}