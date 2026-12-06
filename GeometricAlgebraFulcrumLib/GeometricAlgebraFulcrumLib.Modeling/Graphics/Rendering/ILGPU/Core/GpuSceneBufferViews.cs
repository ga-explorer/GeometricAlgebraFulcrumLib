using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;
using ILGPU;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;

public struct GpuSceneBufferViews
{
    public ArrayView<GpuInstance> Instances;
    public ArrayView<GpuBvhNode> BvhNodes;
    public ArrayView<GpuSphereData> Spheres;
    public ArrayView<GpuEllipsoidData> Ellipsoids;
    public ArrayView<GpuCapsuleData> Capsules;
    public ArrayView<GpuBoxData> Boxes;
    public ArrayView<GpuPlaneData> Planes;
    public ArrayView<GpuTriangleData> Triangles;
    public ArrayView<GpuQuadData> Quads;
    public ArrayView<GpuDiskData> Disks;
    public ArrayView<GpuRingData> Rings;
    public ArrayView<GpuCylinderData> Cylinders;
    public ArrayView<GpuConeData> Cones;
    public ArrayView<GpuSdfNode> SdfNodes;
    public ArrayView<GpuMaterial> Materials;
    public ArrayView<GpuLight> Lights;

    // Texture data - single large buffer (texture atlas)
    public ArrayView<byte> TextureAtlas;
    public ArrayView<GpuTextureData> TextureInfos;
}