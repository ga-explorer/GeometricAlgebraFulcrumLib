using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host;

// ========================================================================
// UPDATED SCENE DATA WITH TEXTURED MATERIALS
// ========================================================================

public class GpuSceneData
{
    public GpuInstance[] Instances;
    public GpuBvhNode[] BVHNodes;
    public GpuSphereData[] Spheres;
    public GpuEllipsoidData[] Ellipsoids;
    public GpuCapsuleData[] Capsules;
    public GpuBoxData[] Boxes;
    public GpuPlaneData[] Planes;
    public GpuTriangleData[] Triangles;
    public GpuQuadData[] Quads;
    public GpuDiskData[] Disks;
    public GpuRingData[] Rings;
    public GpuCylinderData[] Cylinders;
    public GpuConeData[] Cones;
    public GpuSdfNode[] SdfNodes;
    public GpuMaterial[] Materials;
    public GpuLight[] Lights;
}