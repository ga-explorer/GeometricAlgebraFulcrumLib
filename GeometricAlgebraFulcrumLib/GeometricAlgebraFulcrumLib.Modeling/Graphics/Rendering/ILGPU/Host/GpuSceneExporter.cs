//using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
//using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;
//using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

//namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host;

//public static class GpuSceneExporter
//{
//    public static GpuSceneData ExportFromGa(DummyGaScene gaScene)
//    {
//        // This is a bridge from your GA library.
//        // For demonstration, we create a simple scene with a sphere and a plane.

//        List<GpuInstance> instances = new List<GpuInstance>();
//        List<GpuSphereData> spheres = new List<GpuSphereData>();
//        List<GpuBoxData> boxes = new List<GpuBoxData>();
//        List<GpuPlaneData> planes = new List<GpuPlaneData>();
//        List<GpuTriangleData> triangles = new List<GpuTriangleData>();
//        List<GpuDiskData> disks = new List<GpuDiskData>();
//        List<GpuCylinderData> cylinders = new List<GpuCylinderData>();
//        List<GpuConeData> cones = new List<GpuConeData>();
//        List<GpuEllipsoidData> ellipsoids = new List<GpuEllipsoidData>();
//        List<GpuCapsuleData> capsules = new List<GpuCapsuleData>();
//        List<GpuQuadData> quads = new List<GpuQuadData>();
//        List<GpuRingData> rings = new List<GpuRingData>();
//        List<GpuSdfNode> sdfNodes = new List<GpuSdfNode>();
//        List<GpuMaterial> materials = new List<GpuMaterial>();
//        List<GpuLight> lights = new List<GpuLight>();
        
//        // Material 0: red diffuse
//        materials.Add(new GpuMaterial
//        {
//            Albedo = new GpuFloat32Vector3(0.8f, 0.2f, 0.2f),
//            Emission = GpuFloat32Vector3.Zero,
//            Roughness = 0.5f,
//            Metallic = 0.0f,
//            IOR = 1.0f,
//            Type = 0
//        });

//        // Material 1: green metallic
//        materials.Add(new GpuMaterial
//        {
//            Albedo = new GpuFloat32Vector3(0.2f, 0.8f, 0.2f),
//            Emission = GpuFloat32Vector3.Zero,
//            Roughness = 0.2f,
//            Metallic = 1.0f,
//            IOR = 1.0f,
//            Type = 1
//        });

//        // Material 2: blue diffuse
//        materials.Add(new GpuMaterial
//        {
//            Albedo = new GpuFloat32Vector3(0.2f, 0.2f, 0.8f),
//            Emission = GpuFloat32Vector3.Zero,
//            Roughness = 0.5f,
//            Metallic = 0.0f,
//            IOR = 1.0f,
//            Type = 0
//        });

//        // Material 3: light emissive
//        materials.Add(new GpuMaterial
//        {
//            Albedo = GpuFloat32Vector3.One,
//            Emission = new GpuFloat32Vector3(10.0f, 10.0f, 10.0f),
//            Roughness = 0.0f,
//            Metallic = 0.0f,
//            IOR = 1.0f,
//            Type = 3
//        });

//        // ---- Sphere at (0,0,0) with radius 1.5 ----
//        int sphereIdx = spheres.Count;
//        spheres.Add(new GpuSphereData { Radius = 1.5f });
//        GpuMatrix4x4 trans = GpuMatrix4x4.CreateTranslation(new GpuFloat32Vector3(0, 0, 0));
//        GpuMatrix4x4.Invert(trans, out GpuMatrix4x4 transInv);
//        instances.Add(new GpuInstance
//        {
//            Type = GpuPrimitiveType.Sphere,
//            PrimitiveIndex = sphereIdx,
//            MaterialIndex = 0,
//            Transform = trans,
//            InverseTransform = transInv
//        });

//        // ---- Box at (2, 0, 0) ----
//        int boxIdx = boxes.Count;
//        boxes.Add(new GpuBoxData { HalfExtents = new GpuFloat32Vector3(0.8f, 0.8f, 0.8f) });
//        trans = GpuMatrix4x4.CreateTranslation(new GpuFloat32Vector3(2, 0, 0));
//        GpuMatrix4x4.Invert(trans, out GpuMatrix4x4 transInv1);
//        instances.Add(new GpuInstance
//        {
//            Type = GpuPrimitiveType.Box,
//            PrimitiveIndex = boxIdx,
//            MaterialIndex = 1,
//            Transform = trans,
//            InverseTransform = transInv1
//        });

//        // ---- Plane (ground) ----
//        int planeIdx = planes.Count;
//        planes.Add(new GpuPlaneData { Normal = GpuFloat32Vector3.UnitY, Distance = -1.8f });
//        trans = GpuMatrix4x4.Identity;
//        instances.Add(new GpuInstance
//        {
//            Type = GpuPrimitiveType.Plane,
//            PrimitiveIndex = planeIdx,
//            MaterialIndex = 2,
//            Transform = trans,
//            InverseTransform = trans
//        });

//        // ---- Light source (emissive sphere) ----
//        int lightSphereIdx = spheres.Count;
//        spheres.Add(new GpuSphereData { Radius = 0.5f });
//        trans = GpuMatrix4x4.CreateTranslation(new GpuFloat32Vector3(-3, 2, 0));
//        GpuMatrix4x4.Invert(trans, out GpuMatrix4x4 transInv2);
//        instances.Add(new GpuInstance
//        {
//            Type = GpuPrimitiveType.Sphere,
//            PrimitiveIndex = lightSphereIdx,
//            MaterialIndex = 3,
//            Transform = trans,
//            InverseTransform = transInv2
//        });
//        // Also add a point light
//        lights.Add(new GpuLight
//        {
//            Position = new GpuFloat32Vector3(-3, 2, 0),
//            Color = GpuFloat32Vector3.One,
//            Intensity = 5.0f,
//            Type = 0,
//            Direction = GpuFloat32Vector3.Zero
//        });

//        // ---- Build BVH ----
//        // DEBUG TOGGLE: flip this to 1 to restore BVH later
//        bool useBvh = false;

//        GpuInstance[] instanceArray = instances.ToArray();
//        GpuBvhNode[] bvhNodes;

//        if (useBvh)
//        {
//            GpuBvhBuilder builder = new GpuBvhBuilder();
//            // Build reorders instanceArray IN-PLACE to match leaf indices
//            bvhNodes = builder.Build(
//                instanceArray,
//                spheres.ToArray(),
//                ellipsoids.ToArray(),
//                capsules.ToArray(),
//                boxes.ToArray(),
//                planes.ToArray(),
//                triangles.ToArray(),
//                quads.ToArray(),
//                disks.ToArray(),
//                rings.ToArray(),
//                cylinders.ToArray(),
//                cones.ToArray(),
//                sdfNodes.ToArray());
//        }
//        else
//        {
//            // Flat-array mode: empty BVH buffer, instances stay in original order
//            bvhNodes = new GpuBvhNode[0];
//        }

//        return new GpuSceneData()
//        {
//            // FIXED: use the same array that the BVH was built against (or original order for flat mode)
//            Instances = instanceArray,
//            BVHNodes = bvhNodes,
//            Spheres = spheres.ToArray(),
//            Ellipsoids = ellipsoids.ToArray(),
//            Capsules = capsules.ToArray(),
//            Boxes = boxes.ToArray(),
//            Planes = planes.ToArray(),
//            Triangles = triangles.ToArray(),
//            Quads = quads.ToArray(),
//            Disks = disks.ToArray(),
//            Rings = rings.ToArray(),
//            Cylinders = cylinders.ToArray(),
//            Cones = cones.ToArray(),
//            SdfNodes = sdfNodes.ToArray(),
//            Materials = materials.ToArray(),
//            Lights = lights.ToArray()
//        };
//    }
//}