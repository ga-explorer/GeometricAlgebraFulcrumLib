using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

public struct GpuRenderParameters
{
    public GpuCamera Camera;
    public int Width;
    public int Height;
    public int SamplesPerPixel;
    public int MaxDepth;
    public int FrameIndex; // Added to prevent static noise across frames
    public int UseBvh = GpuInt32.True;   // 1 = use BVH traversal, 0 = linear flat-array scan

    public GpuRenderParameters()
    {
    }
}