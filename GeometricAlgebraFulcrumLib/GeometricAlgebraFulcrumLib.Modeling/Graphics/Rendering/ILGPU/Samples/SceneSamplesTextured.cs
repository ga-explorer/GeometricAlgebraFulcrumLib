// ============================================================================
// UPDATED SAMPLE SCENE WITH TEXTURES
// ============================================================================
// Demonstrates how to use the textured material system
// ============================================================================

using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Samples
{
    public static class SceneSamplesTextured
    {
        public static void RenderTexturedScene()
        {
            const int width = 1280;
            const int height = 720;

            using var tracer = new GpuRayTracer(width, height);
            var sceneData = BuildTexturedScene(tracer.Textures);
            tracer.UploadScene(sceneData);

            var cam = GpuCamera.CreateCamera(
                origin: new GpuFloat32Vector3(0, 5, 10),
                lookAt: GpuFloat32Vector3.Zero,
                up: GpuFloat32Vector3.UnitY,
                fov: 45.0f,
                aspect: (float)width / height,
                aperture: 0.0f,
                focusDist: 10.0f,
                orthographic: false
            );

            tracer.RenderFrame(cam, samplesPerPixel: 64, maxDepth: 8, frameIndex: 0, 
                outputPath: @"D:\textured_scene.png");
            Console.WriteLine("Textured scene rendered.");
        }

        public static GpuSceneData BuildTexturedScene(GpuTextureManager texManager)
        {
            var instances = new List<GpuInstance>();
            var materials = new List<GpuMaterial>();
            var lights = new List<GpuLight>();

            var spheres = new List<GpuSphereData>();
            var boxes = new List<GpuBoxData>();
            var planes = new List<GpuPlaneData>();
            var triangles = new List<GpuTriangleData>();
            var disks = new List<GpuDiskData>();
            var cylinders = new List<GpuCylinderData>();
            var cones = new List<GpuConeData>();
            var ellipsoids = new List<GpuEllipsoidData>();
            var capsules = new List<GpuCapsuleData>();
            var quads = new List<GpuQuadData>();
            var rings = new List<GpuRingData>();
            var sdfNodes = new List<GpuSdfNode>();

            // =====================================================================
            // CREATE PROCEDURAL TEXTURES
            // =====================================================================

            int checkerTex = texManager.CreateCheckerboardTexture(squares: 8, squareSize: 64);
            int noiseTex = texManager.CreateNoiseTexture(width: 256, height: 256);
            int uvDebugTex = texManager.CreateUvDebugTexture(size: 256);

            // You can also load from file:
            // int brickTex = texManager.LoadTexture(@"C:	exturesrick.png", scaleX: 2, scaleY: 2);
            // int woodTex = texManager.LoadTexture(@"C:	extures\wood.jpg");

            // =====================================================================
            // MATERIALS
            // =====================================================================

            // Material 0: Checkerboard floor
            materials.Add(new GpuMaterial
            {
                Albedo = new GpuFloat32Vector3(1.0f),
                Emission = GpuFloat32Vector3.Zero,
                Roughness = 0.8f,
                Metallic = 0.0f,
                IOR = 1.0f,
                Type = 0,
                AlbedoTexIndex = checkerTex,
                RoughnessTexIndex = -1,
                MetallicTexIndex = -1,
                NormalTexIndex = -1,
                EmissionTexIndex = -1
            });

            // Material 1: Noisy rough metal
            materials.Add(new GpuMaterial
            {
                Albedo = new GpuFloat32Vector3(0.8f, 0.6f, 0.3f),  // Gold-ish
                Emission = GpuFloat32Vector3.Zero,
                Roughness = 0.3f,
                Metallic = 1.0f,
                IOR = 1.0f,
                Type = 1,
                AlbedoTexIndex = -1,
                RoughnessTexIndex = noiseTex,  // Varying roughness
                MetallicTexIndex = -1,
                NormalTexIndex = -1,
                EmissionTexIndex = -1
            });

            // Material 2: UV debug (shows mapping is correct)
            materials.Add(new GpuMaterial
            {
                Albedo = new GpuFloat32Vector3(1.0f),
                Emission = GpuFloat32Vector3.Zero,
                Roughness = 0.5f,
                Metallic = 0.0f,
                IOR = 1.0f,
                Type = 0,
                AlbedoTexIndex = uvDebugTex,
                RoughnessTexIndex = -1,
                MetallicTexIndex = -1,
                NormalTexIndex = -1,
                EmissionTexIndex = -1
            });

            // Material 3: Emissive light
            materials.Add(new GpuMaterial
            {
                Albedo = GpuFloat32Vector3.One,
                Emission = new GpuFloat32Vector3(10.0f, 8.0f, 6.0f),  // Warm light
                Roughness = 0.0f,
                Metallic = 0.0f,
                IOR = 1.0f,
                Type = 3,
                AlbedoTexIndex = -1,
                RoughnessTexIndex = -1,
                MetallicTexIndex = -1,
                NormalTexIndex = -1,
                EmissionTexIndex = -1
            });

            // =====================================================================
            // GEOMETRY
            // =====================================================================

            // Ground plane with checkerboard
            int planeIdx = planes.Count;
            planes.Add(new GpuPlaneData { Normal = GpuFloat32Vector3.UnitY, Distance = -1.0f });
            instances.Add(new GpuInstance 
            { 
                Type = GpuPrimitiveType.Plane, 
                PrimitiveIndex = planeIdx, 
                MaterialIndex = 0,  // checkerboard
                Transform = GpuMatrix4X4.Identity, 
                InverseTransform = GpuMatrix4X4.Identity 
            });

            // Sphere with UV debug texture (shows sphere mapping)
            AddPrimitive(GpuPrimitiveType.Sphere, new GpuSphereData { Radius = 0.8f }, spheres, 
                new GpuFloat32Vector3(-2, 0.5f, 0), materialIndex: 2);

            // Box with gold metal + noise roughness
            AddPrimitive(GpuPrimitiveType.Box, new GpuBoxData { HalfExtents = new GpuFloat32Vector3(0.5f) }, boxes, 
                new GpuFloat32Vector3(0, 0.5f, 0), materialIndex: 1);

            // Ellipsoid
            AddPrimitive(GpuPrimitiveType.Ellipsoid, new GpuEllipsoidData { Radii = new GpuFloat32Vector3(0.5f, 0.8f, 0.5f) }, 
                ellipsoids, new GpuFloat32Vector3(2, 0.5f, 0), materialIndex: 2);

            // Capsule
            AddPrimitive(GpuPrimitiveType.Capsule, new GpuCapsuleData { Radius = 0.3f, HalfHeight = 0.5f }, 
                capsules, new GpuFloat32Vector3(-2, 2.5f, 0), materialIndex: 1);

            // Cylinder
            AddPrimitive(GpuPrimitiveType.Cylinder, new GpuCylinderData { Radius = 0.3f, HalfHeight = 0.5f }, 
                cylinders, new GpuFloat32Vector3(0, 2.5f, 0), materialIndex: 0);

            // Cone
            AddPrimitive(GpuPrimitiveType.Cone, new GpuConeData { Radius = 0.5f, HalfHeight = 0.8f }, 
                cones, new GpuFloat32Vector3(2, 2.5f, 0), materialIndex: 2);

            // Disk
            AddPrimitive(GpuPrimitiveType.Disk, new GpuDiskData { Radius = 0.5f }, disks, 
                new GpuFloat32Vector3(-2, 4.5f, 0), materialIndex: 0);

            // Ring
            AddPrimitive(GpuPrimitiveType.Ring, new GpuRingData { InnerRadius = 0.3f, OuterRadius = 0.6f }, 
                rings, new GpuFloat32Vector3(0, 4.5f, 0), materialIndex: 1);

            // Quad with UV debug
            AddPrimitive(GpuPrimitiveType.Quad, new GpuQuadData { HalfExtents = new GpuFloat32Vector2(0.5f, 0.5f) }, 
                quads, new GpuFloat32Vector3(2, 4.5f, 0), materialIndex: 2);

            // Triangle
            AddPrimitive(GpuPrimitiveType.Triangle, new GpuTriangleData 
            { 
                V0 = new GpuFloat32Vector3(0, 0.5f, 0), 
                V1 = new GpuFloat32Vector3(-0.5f, -0.5f, 0), 
                V2 = new GpuFloat32Vector3(0.5f, -0.5f, 0), 
                Normal = GpuFloat32Vector3.UnitZ 
            }, triangles, new GpuFloat32Vector3(-2, 6.5f, 0), materialIndex: 0);

            // Light sphere
            AddPrimitive(GpuPrimitiveType.Sphere, new GpuSphereData { Radius = 0.3f }, spheres, 
                new GpuFloat32Vector3(5, 5, 5), materialIndex: 3);

            // Point light
            lights.Add(new GpuLight
            {
                Position = new GpuFloat32Vector3(5, 5, 5),
                Color = GpuFloat32Vector3.One,
                Intensity = 50.0f,
                Type = 0,
                Direction = GpuFloat32Vector3.Zero
            });

            // Additional fill light
            lights.Add(new GpuLight
            {
                Position = new GpuFloat32Vector3(-5, 3, -5),
                Color = new GpuFloat32Vector3(0.5f, 0.6f, 0.8f),  // Cool blue fill
                Intensity = 20.0f,
                Type = 0,
                Direction = GpuFloat32Vector3.Zero
            });

            // =====================================================================
            // BUILD BVH
            // =====================================================================

            var builder = new GpuBvhBuilder();
            var bvhNodes = builder.Build(
                instances.ToArray(), 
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
                sdfNodes.ToArray()
            );

            return new GpuSceneData
            {
                Instances = instances.ToArray(), 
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
                Lights = lights.ToArray()
            };

            // ------------------------------------------------------------------
            // Define AddPrimitive as a local function to capture instances
            // ------------------------------------------------------------------
            void AddPrimitive<T>(GpuPrimitiveType type, T data, List<T> list, GpuFloat32Vector3 position, float scale = 1.0f, int materialIndex = 0)
            {
                int index = list.Count;
                list.Add(data);
                var trans = GpuMatrix4X4.CreateScale(scale) * GpuMatrix4X4.CreateTranslation(position);
                GpuMatrix4X4.Invert(trans, out var inv);
        
                // Actually add the instance to the scene
                instances.Add(new GpuInstance 
                { 
                    Type = type, 
                    PrimitiveIndex = index, 
                    MaterialIndex = materialIndex, 
                    Transform = trans, 
                    InverseTransform = inv 
                });
            }
        }

    }
}