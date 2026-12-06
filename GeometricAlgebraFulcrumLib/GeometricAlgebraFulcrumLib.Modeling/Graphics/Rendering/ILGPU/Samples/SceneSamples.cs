using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Samples;

public static class SceneSamples
{
    // Replace in GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Samples.SceneSamples
    public static void RenderAllPrimitivesScene()
    {
        const int width = 1280;
        const int height = 720;
    
        using GpuRayTracer tracer = new GpuRayTracer(width, height);
        GpuSceneData sceneData = BuildFullScene();
        tracer.UploadScene(sceneData);

        GpuCamera cam = GpuCamera.CreateCamera(
            origin: new GpuFloat32Vector3(0, 5, 10),
            lookAt: GpuFloat32Vector3.Zero,
            up: GpuFloat32Vector3.UnitY,
            fov: 45.0f,
            aspect: (float)width / height,
            aperture: 0.0f,
            focusDist: 10.0f,
            orthographic: false
        );

        tracer.RenderFrame(
            cam, 
            samplesPerPixel: 1024, 
            maxDepth: 8, 
            frameIndex: 0, 
            outputPath: @"D:\all_primitives.png"
        );
        Console.WriteLine("Scene rendered to all_primitives.png");
    }

    public static GpuSceneData BuildFullScene()
    {
        List<GpuInstance> instances = [];
        List<GpuMaterial> materials = [];
        
        // Primitive Lists
        List<GpuSphereData> spheres = [];
        List<GpuBoxData> boxes = [];
        List<GpuPlaneData> planes = []; // Left empty deliberately
        List<GpuTriangleData> triangles = [];
        List<GpuDiskData> disks = [];
        List<GpuCylinderData> cylinders = [];
        List<GpuConeData> cones = [];
        List<GpuEllipsoidData> ellipsoids = [];
        List<GpuCapsuleData> capsules = [];
        List<GpuQuadData> quads = [];
        List<GpuRingData> rings = [];
        List<GpuSdfNode> sdfNodes = []; 

        // Add a default diffuse material
        materials.Add(new GpuMaterial()
        {
            Albedo = new GpuFloat32Vector3(0.7f), 
            Roughness = 0.5f, 
            Metallic = 0.0f, 
            Type = 0
        });

        // FIX: Replaced Infinite Plane with a massive finite Box for safe BVH bounding
        // Center the box slightly lower so its top surface sits perfectly at y = -1.0f
        AddPrimitive(
            GpuPrimitiveType.Box, 
            new GpuBoxData { HalfExtents = new GpuFloat32Vector3(100f, 0.05f, 100f) }, 
            boxes, 
            new GpuFloat32Vector3(0, -1.05f, 0)
        );

        // Add all requested primitives
        AddPrimitive(GpuPrimitiveType.Sphere, new GpuSphereData { Radius = 0.5f }, spheres, new GpuFloat32Vector3(-3, 0, 0));
        AddPrimitive(GpuPrimitiveType.Box, new GpuBoxData { HalfExtents = new GpuFloat32Vector3(0.5f) }, boxes, new GpuFloat32Vector3(-1.5f, 0, 0));
        AddPrimitive(GpuPrimitiveType.Ellipsoid, new GpuEllipsoidData { Radii = new GpuFloat32Vector3(0.5f, 0.8f, 0.5f) }, ellipsoids, new GpuFloat32Vector3(0, 0, 0));
        AddPrimitive(GpuPrimitiveType.Capsule, new GpuCapsuleData { Radius = 0.3f, HalfHeight = 0.5f }, capsules, new GpuFloat32Vector3(1.5f, 0, 0));
        AddPrimitive(GpuPrimitiveType.Cylinder, new GpuCylinderData { Radius = 0.3f, HalfHeight = 0.5f }, cylinders, new GpuFloat32Vector3(3, 0, 0));
        AddPrimitive(GpuPrimitiveType.Cone, new GpuConeData { Radius = 0.5f, HalfHeight = 0.8f }, cones, new GpuFloat32Vector3(-3, 2, 0));
        AddPrimitive(GpuPrimitiveType.Disk, new GpuDiskData { Radius = 0.5f }, disks, new GpuFloat32Vector3(-1.5f, 2, 0));
        AddPrimitive(GpuPrimitiveType.Ring, new GpuRingData { InnerRadius = 0.3f, OuterRadius = 0.6f }, rings, new GpuFloat32Vector3(0, 2, 0));
        AddPrimitive(GpuPrimitiveType.Quad, new GpuQuadData { HalfExtents = new GpuFloat32Vector2(0.5f, 0.5f) }, quads, new GpuFloat32Vector3(1.5f, 2, 0));
        
        // Triangle remains untouched
        AddPrimitive(GpuPrimitiveType.Triangle, new GpuTriangleData { V0 = new GpuFloat32Vector3(0, 0.5f, 0), V1 = new GpuFloat32Vector3(-0.5f, -0.5f, 0), V2 = new GpuFloat32Vector3(0.5f, -0.5f, 0), Normal = GpuFloat32Vector3.UnitZ }, triangles, new GpuFloat32Vector3(3, 2, 0));
        
        GpuInstance[] instanceArray = instances.ToArray();
        GpuBvhNode[] bvhNodes;

        var useBvh = true;
        if (useBvh)
        {
            GpuBvhBuilder builder = new GpuBvhBuilder();

            // Build reorders instanceArray IN-PLACE to match leaf indices
            bvhNodes = builder.Build(
                instanceArray,
                spheres.ToArray(),
                ellipsoids.ToArray(),
                capsules.ToArray(),
                boxes.ToArray(),
                planes.ToArray(),
                triangles.ToArray(),
                quads.ToArray(),
                disks.ToArray(),
                rings.ToArray(),
                cylinders.ToArray(),
                cones.ToArray(),
                sdfNodes.ToArray());
        }
        else
        {
            // Flat-array mode: empty BVH buffer, instances stay in original order
            bvhNodes = [];
        }

        return new GpuSceneData()
        {
            Instances = instanceArray,   // <-- USE THE SORTED ARRAY
            BVHNodes = bvhNodes,
            Spheres = spheres.ToArray(),
            Ellipsoids = ellipsoids.ToArray(),
            Capsules = capsules.ToArray(),
            Boxes = boxes.ToArray(),
            Planes = planes.ToArray(),
            Triangles = triangles.ToArray(),
            Quads = quads.ToArray(),
            Disks = disks.ToArray(),
            Rings = rings.ToArray(),
            Cylinders = cylinders.ToArray(),
            Cones = cones.ToArray(),
            SdfNodes = sdfNodes.ToArray(),
            Materials = materials.ToArray(),
            Lights =
            [
                new GpuLight
                {
                    Position = new GpuFloat32Vector3(0, 10, 5),
                    Color = GpuFloat32Vector3.One,
                    Intensity = 10f,
                    Type = 0
                }
            ]
        };

        // Helper to add primitive
        void AddPrimitive<T>(GpuPrimitiveType type, T data, List<T> list, GpuFloat32Vector3 position, float scale = 1.0f)
        {
            int index = list.Count;
            list.Add(data);
            GpuMatrix4X4 trans = GpuMatrix4X4.CreateScale(scale) * GpuMatrix4X4.CreateTranslation(position);
            GpuMatrix4X4.Invert(trans, out GpuMatrix4X4 inv);
            instances.Add(new GpuInstance { Type = type, PrimitiveIndex = index, MaterialIndex = 0, Transform = trans, InverseTransform = inv });
        }
    }
}