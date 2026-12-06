using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Engine;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Scene;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Samples;

public static class RenderEngineSamples
{
    
    public enum SelectedEntity 
    { 
        None, Cube, Sphere, Torus, Cone, Cylinder, HemiSphere, 
        TrefoilKnot, Rectangle, RegularPolygon, Capsule, TorusKnot, 
        HeightMap, CubicMap 
    }

    public class SceneItem
    {
        public SelectedEntity Type { get; init; }
        
        public RaylibRenderNode Node { get; init; }
    }
    
    public static void Example1()
    {
        const int screenWidth = 1280;
        const int screenHeight = 720;

        using var app = new RaylibAppComposer()
            .WithWindow(screenWidth, screenHeight, "Raylib 3D Scene - RenderSystem Pipeline")
            .WithBackgroundColor(RaylibColorUtils.DarkGray)
            .Compose();

        var camera = new RaylibCamera3D(
            new Vector3(0.0f, 10.0f, 14.0f),
            new Vector3(0.0f, 0.0f, 0.0f),
            new Vector3(0.0f, 1.0f, 0.0f),
            45.0f,
            CameraProjection.Perspective
        );

        Vector3 lightPosition = new Vector3(8.0f, 8.0f, 8.0f);

        // --- NEW: Initialize the RenderSystem and load the Shader natively ---
        var renderSystem = new RaylibRenderEngine();
        using var phongShader = RaylibShader.Lighting.Phong();

        // --- 2. Generate Base Textures & Images ---
        Texture2D checkeredTexture =
            RaylibTextureUtils.Checked(256, 256, 32, 32, RaylibColorUtils.RayWhite, RaylibColorUtils.Gray);

        var heightMapImg = RaylibImageUtils.PerlinNoise(64, 64, 0, 0, 4.0f);
        var heightMapMesh = RaylibMeshUtils.HeightMap(heightMapImg, new Vector3(3.0f, 1.0f, 3.0f));
        heightMapImg.Unload();

        var cubicMapImg = RaylibImageUtils.Checked(16, 16, 1, 1, RaylibColorUtils.White, RaylibColorUtils.Black);
        var cubicMapMesh = RaylibMeshUtils.CubicMap(cubicMapImg, new Vector3(0.2f, 0.2f, 0.2f));
        cubicMapImg.Unload();

        // --- 3. Generate Primitive Grid Data ---
        var meshData = new (SelectedEntity Type, Mesh Mesh, Vector3 Pos, Color Col)[]
        {
            (SelectedEntity.Cube, RaylibMeshUtils.Cube(1.5f, 1.5f, 1.5f), new Vector3(-4.5f, 0, -4.5f),
                RaylibColorUtils.White),
            (SelectedEntity.Sphere, RaylibMeshUtils.Sphere(1.0f, 32, 32), new Vector3(-1.5f, 0, -4.5f),
                RaylibColorUtils.Red),
            (SelectedEntity.Torus, RaylibMeshUtils.Torus(0.6f, 1.2f, 16, 32), new Vector3(1.5f, 0, -4.5f),
                RaylibColorUtils.Blue),
            (SelectedEntity.Cone, RaylibMeshUtils.Cone(1.0f, 2.0f, 32), new Vector3(4.5f, 0, -4.5f),
                RaylibColorUtils.Green),

            (SelectedEntity.Cylinder, RaylibMeshUtils.Cylinder(1.0f, 2.0f, 32), new Vector3(-4.5f, 0, -1.5f),
                RaylibColorUtils.Yellow),
            (SelectedEntity.HemiSphere, RaylibMeshUtils.HemiSphere(1.0f, 16, 32), new Vector3(-1.5f, 0, -1.5f),
                RaylibColorUtils.Orange),
            (SelectedEntity.TrefoilKnot, RaylibMeshUtils.TrefoilKnot(0.5f, 1.0f, 16, 64), new Vector3(1.5f, 0, -1.5f),
                RaylibColorUtils.Purple),
            (SelectedEntity.Rectangle, RaylibMeshUtils.Rectangle(2.0f, 2.0f, 2, 2), new Vector3(4.5f, 0, -1.5f),
                RaylibColorUtils.Magenta),

            (SelectedEntity.RegularPolygon, RaylibMeshUtils.RegularPolygon(6, 1.5f), new Vector3(-4.5f, 0, 1.5f),
                RaylibColorUtils.Brown),
            (SelectedEntity.Capsule, RaylibMeshUtils.Capsule(0.5f, 2.0f, 16, 16), new Vector3(-1.5f, 0, 1.5f),
                RaylibColorUtils.Beige),
            (SelectedEntity.TorusKnot, RaylibMeshUtils.TorusKnot(0.8f, 0.25f, 64, 16, 2, 3), new Vector3(1.5f, 0, 1.5f),
                RaylibColorUtils.Lime),
            (SelectedEntity.HeightMap, heightMapMesh, new Vector3(4.5f, -0.5f, 1.5f), RaylibColorUtils.Gold),

            (SelectedEntity.CubicMap, cubicMapMesh, new Vector3(0.0f, 0, 4.5f), RaylibColorUtils.Pink)
        };

        // --- 4. Construct Scene Items Loop ---
        List<SceneItem> sceneItems = new List<SceneItem>();

        foreach (var data in meshData)
        {
            var material = new RaylibPhongMaterial(phongShader)
            {
                Ka = new Vector3(0.15f, 0.15f, 0.15f),
                Kd = new Vector3(0.85f, 0.85f, 0.85f), // Revert to uniform scalar
                Ks = new Vector3(0.9f, 0.9f, 0.9f),
                Kn = 32.0f,
                LightPos = lightPosition
            };

            // Apply checkered texture specifically to the Cube
            if (data.Type == SelectedEntity.Cube)
            {
                material.DiffuseMap = checkeredTexture;
            }

            var valueTuple = data;
            var node = new RaylibRenderNode
            {
                Mesh = data.Mesh,
                Material = material,
                Transform = Matrix4x4.CreateTranslation(data.Pos),
                WorldBounds = valueTuple.Mesh.GetBoundingBox(),
                BaseColor = data.Col // Pass the color here!
            };

            sceneItems.Add(new SceneItem
            {
                Type = data.Type,
                Node = node
            });
        }

        SelectedEntity currentSelection = SelectedEntity.None;

        // --- 5. Execution ---
        app.Run(OnUpdate, OnDraw);

        // --- 6. Cleanup ---
        checkeredTexture.Unload();
        // Models are no longer allocated; no model cleanup loop is required!

        return;

        void OnUpdate()
        {
            camera.Update(CameraMode.Orbital);

            if (MouseButton.Left.IsPressed())
            {
                currentSelection = SelectedEntity.None;
                Ray ray = camera.GetScreenToWorldRay(RaylibInputUtils.GetMousePosition());
                float closestDistance = float.MaxValue;

                foreach (var item in sceneItems)
                {
                    // Accessing underlying nodes instead of model properties
                    RayCollision hit = RaylibCollisionUtils.RayMesh(ray, item.Node.Mesh, item.Node.Transform);

                    if (hit.Hit && hit.Distance < closestDistance)
                    {
                        currentSelection = item.Type;
                        closestDistance = hit.Distance;
                    }
                }
            }
        }

        // --- Define your immediate-mode 3D debug draws ---
        void DrawDebug3D()
        {
            // DRAW WIREFRAME HIGHLIGHT
            if (currentSelection != SelectedEntity.None)
            {
                var activeItem = sceneItems.Find(x => x.Type == currentSelection);
                if (activeItem != null)
                {
                    var nodeMesh = activeItem.Node.Mesh;
                    BoundingBox box = nodeMesh.GetBoundingBox();
                    float padding = 0.08f;

                    box.Min += activeItem.Node.Transform.Translation - new Vector3(padding);
                    box.Max += activeItem.Node.Transform.Translation + new Vector3(padding);

                    RaylibDraw3D.BoundingBox(box, RaylibColorUtils.Green);
                }
            }

            RaylibDraw3D.Sphere(lightPosition, 0.2f, RaylibColorUtils.Yellow);
            RaylibDraw3D.Grid(20, 1.0f);
        }

        void OnDraw()
        {
            // Submit items to the RenderSystem queue
            foreach (var item in sceneItems)
            {
                // Update specific uniforms that depend on frame calculations
                if (item.Node.Material is RaylibPhongMaterial phongMat)
                {
                    phongMat.ViewPos = camera.Position;
                }

                renderSystem.Submit(item.Node);
            }

            // --- Dispatch optimized rendering AND inject the debug drawing ---
            // Note: camera.BeginDrawing() is removed because RenderSystem handles it!
            renderSystem.Draw(camera, DrawDebug3D);

            // --- Draw 2D Overlay Elements ---
            RaylibDraw.Fps(10, 10);
            RaylibDraw.Text("Raylib-cs 3D Scene - RenderSystem Architecture", 10, 40, 20, RaylibColorUtils.RayWhite);
            RaylibDraw.Text($"Selected: {currentSelection}", 10, 70, 20, RaylibColorUtils.Green);
        }
    }
    
    public static void Example2()
    {
        const int screenWidth = 1280;
        const int screenHeight = 720;

        using var app = new RaylibAppComposer()
            .WithWindow(screenWidth, screenHeight, "Raylib 3D Scene - RaylibScene3D Architecture")
            .WithBackgroundColor(RaylibColorUtils.DarkGray)
            .Compose();

        var camera = new RaylibCamera3D(
            new Vector3(0.0f, 10.0f, 14.0f),
            new Vector3(0.0f, 0.0f, 0.0f),
            new Vector3(0.0f, 1.0f, 0.0f),
            45.0f,
            CameraProjection.Perspective
        );

        Vector3 lightPosition = new Vector3(8.0f, 8.0f, 8.0f);

        // --- 1. Initialize the RenderSystem and load Shader ---
        var renderEngine = new RaylibRenderEngine();
        using var phongShader = RaylibShader.Lighting.Phong();

        // --- 2. Generate Base Textures & Images ---
        Texture2D checkeredTexture =
            RaylibTextureUtils.Checked(256, 256, 32, 32, RaylibColorUtils.RayWhite, RaylibColorUtils.Gray);

        var heightMapImg = RaylibImageUtils.PerlinNoise(64, 64, 0, 0, 4.0f);
        var cubicMapImg = RaylibImageUtils.Checked(16, 16, 1, 1, RaylibColorUtils.White, RaylibColorUtils.Black);

        // Utility to quickly spin up default Phong materials
        RaylibPhongMaterial CreateMaterial() => 
            phongShader.CreateMaterial(lightPosition, 0.15f, 0.85f, 0.9f, 32.0f);

        var cubeMaterial = CreateMaterial();
        cubeMaterial.DiffuseMap = checkeredTexture;

        // --- 3. Initialize the Scene & Populate Nodes ---
        using var scene = new RaylibScene3D(screenWidth, screenHeight)
        {
            Camera = camera,
            LightPosition = lightPosition
        };

        // Construct using chaining
        scene
            .AddCube(
                "Cube", 1.5f, 1.5f, 1.5f, 
                Matrix4x4.CreateTranslation(-4.5f, 0, -4.5f), 
                RaylibColorUtils.White, 
                cubeMaterial
            ).AddSphere(
                "Sphere", 
                1.0f, 32, 32, 
                Matrix4x4.CreateTranslation(-1.5f, 0, -4.5f), 
                RaylibColorUtils.Red, 
                CreateMaterial()
            ).AddTorus(
                "Torus", 
                0.6f, 1.2f, 16, 32, 
                Matrix4x4.CreateTranslation(1.5f, 0, -4.5f), 
                RaylibColorUtils.Blue, 
                CreateMaterial()
            ).AddCone(
                "Cone", 
                1.0f, 2.0f, 32, 
                Matrix4x4.CreateTranslation(4.5f, 0, -4.5f), 
                RaylibColorUtils.Green, 
                CreateMaterial()
            ).AddCylinder(
                "Cylinder", 
                1.0f, 2.0f, 32, 
                Matrix4x4.CreateTranslation(-4.5f, 0, -1.5f), 
                RaylibColorUtils.Yellow, 
                CreateMaterial()
            ).AddHemiSphere(
                "HemiSphere", 
                1.0f, 16, 32, 
                Matrix4x4.CreateTranslation(-1.5f, 0, -1.5f), 
                RaylibColorUtils.Orange, 
                CreateMaterial()
            ).AddTrefoilKnot(
                "TrefoilKnot", 
                0.5f, 1.0f, 16, 64, 
                Matrix4x4.CreateTranslation(1.5f, 0, -1.5f), 
                RaylibColorUtils.Purple, 
                CreateMaterial()
            ).AddRectangle(
                "Rectangle", 
                2.0f, 2.0f, 2, 2, 
                Matrix4x4.CreateTranslation(4.5f, 0, -1.5f), 
                RaylibColorUtils.Magenta, 
                CreateMaterial()
            ).AddRegularPolygon(
                "RegularPolygon", 
                6, 1.5f, 
                Matrix4x4.CreateTranslation(-4.5f, 0, 1.5f), 
                RaylibColorUtils.Brown, 
                CreateMaterial()
            ).AddCapsule(
                "Capsule", 
                0.5f, 2.0f, 16, 16, 
                Matrix4x4.CreateTranslation(-1.5f, 0, 1.5f), 
                RaylibColorUtils.Beige, 
                CreateMaterial()
            ).AddTorusKnot(
                "TorusKnot", 
                0.8f, 0.25f, 64, 16, 2, 3, 
                Matrix4x4.CreateTranslation(1.5f, 0, 1.5f), 
                RaylibColorUtils.Lime, 
                CreateMaterial()
            ).AddHeightMap("HeightMap", 
                heightMapImg, new Vector3(3.0f, 1.0f, 3.0f), 
                Matrix4x4.CreateTranslation(4.5f, -0.5f, 1.5f), 
                RaylibColorUtils.Gold, 
                CreateMaterial()
            ).AddCubicMap(
                "CubicMap", 
                cubicMapImg, new Vector3(0.2f, 0.2f, 0.2f), 
                Matrix4x4.CreateTranslation(0.0f, 0, 4.5f), 
                RaylibColorUtils.Pink, 
                CreateMaterial()
            );

        // We can safely unload images once geometry is constructed by the scene manager[cite: 3, 4]
        heightMapImg.Unload();
        cubicMapImg.Unload();

        string currentSelection = string.Empty;

        // --- 4. Execution ---
        app.Run(OnUpdate, OnDraw);

        // --- 5. Cleanup ---
        checkeredTexture.Unload();
        renderEngine.Dispose();
        // scene.Dispose() is called automatically here because of the 'using' statement!

        return;

        void OnUpdate()
        {
            camera.Update(CameraMode.Orbital);

            if (MouseButton.Left.IsPressed())
            {
                currentSelection = string.Empty;
                Ray ray = camera.GetScreenToWorldRay(RaylibInputUtils.GetMousePosition());
                float closestDistance = float.MaxValue;

                // RaylibScene3D acts as an enumerator over its KVP nodes[cite: 3]
                foreach (var kvp in scene)
                {
                    RayCollision hit = RaylibCollisionUtils.RayMesh(ray, kvp.Value.Mesh, kvp.Value.Transform);

                    if (hit.Hit && hit.Distance < closestDistance)
                    {
                        currentSelection = kvp.Key;
                        closestDistance = hit.Distance;
                    }
                }
            }
        }

        void DrawDebug3D()
        {
            // DRAW WIREFRAME HIGHLIGHT USING SCENE DICTIONARY
            if (!string.IsNullOrEmpty(currentSelection) && scene.TryGetValue(currentSelection, out var activeNode))
            {
                var activeNodeMesh = activeNode.Mesh;
                BoundingBox box = activeNodeMesh.GetBoundingBox();
                float padding = 0.08f;

                box.Min += activeNode.Transform.Translation - new Vector3(padding);
                box.Max += activeNode.Transform.Translation + new Vector3(padding);

                RaylibDraw3D.BoundingBox(box, RaylibColorUtils.Green);
            }

            RaylibDraw3D.Sphere(scene.LightPosition, 0.2f, RaylibColorUtils.Yellow);
            RaylibDraw3D.Grid(20, 1.0f);
        }

        void OnDraw()
        {
            // Access Values directly from the scene dict[cite: 3]
            foreach (var node in scene.Values)
            {
                if (node.Material is RaylibPhongMaterial phongMat)
                {
                    phongMat.ViewPos = camera.Position;
                }

                renderEngine.Submit(node);
            }

            // Dispatch optimized rendering and inject debug drawing[cite: 1]
            renderEngine.Draw(camera, DrawDebug3D);

            // --- Draw 2D Overlay Elements ---
            RaylibDraw.Fps(10, 10);
            RaylibDraw.Text("Raylib-cs 3D Scene - RaylibScene3D Architecture", 10, 40, 20, RaylibColorUtils.RayWhite);
            
            string selectionText = string.IsNullOrEmpty(currentSelection) ? "None" : currentSelection;
            RaylibDraw.Text($"Selected: {selectionText}", 10, 70, 20, RaylibColorUtils.Green);
        }
    }
}