using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Samples.Modeling.Graphics.RaylibCs;

public static unsafe class Samples1
{
    // 1. Expanded Enum to track all available primitives
    public enum SelectedEntity 
    { 
        None, Cube, Sphere, Torus, Cone, Cylinder, HemiSphere, 
        TrefoilKnot, Rectangle, RegularPolygon, Capsule, TorusKnot, 
        HeightMap, CubicMap 
    }

    // 2. Class to easily store and manage scene objects
    private class SceneItem
    {
        public SelectedEntity Type { get; init; }
        
        public Mesh Mesh { get; init; }
        
        public Model Model { get; init; }
        
        public Vector3 Position { get; init; }
        
        public Color BaseColor { get; init; }
    }

    public static void Example1()
    {
        // Increased resolution to properly fit the larger grid of primitives
        const int screenWidth = 1280;
        const int screenHeight = 720;
        
        RaylibWindowUtils.Initialize(screenWidth, screenHeight, "Raylib 3D Scene - All Primitives");
        
        // Pulled the camera further back and up to oversee the grid
        var camera = new Camera3D()
        {
            Position = new Vector3(0.0f, 10.0f, 14.0f),
            Target = new Vector3(0.0f, 0.0f, 0.0f),
            Up = new Vector3(0.0f, 1.0f, 0.0f),
            FovY = 45.0f,
            Projection = CameraProjection.Perspective
        };

        Vector3 lightPosition = new Vector3(8.0f, 8.0f, 8.0f);

        // Load the shader using the static factory and map its locations[cite: 3]
        var phongShader = RaylibShader.Lighting.Phong();
        
        // Create the CPU-side parameter set for the Phong shader[cite: 5]
        var phongShaderParams = phongShader.CreateParameterSet();
        phongShaderParams.SetLightPos(lightPosition);
        
        // --- Generate Base Textures & Images ---
        Texture2D checkeredTexture = RaylibTextureUtils.Checked(256, 256, 32, 32, RaylibColorUtils.RayWhite, RaylibColorUtils.Gray);

        // The HeightMap and CubicMap meshes inherently require an Image to base their geometry on.
        // We generate a quick Perlin Noise map for the HeightMap and a checkered map for the CubicMap.
        Image heightMapImg = RaylibImageUtils.PerlinNoise(64, 64, 0, 0, 4.0f);
        Mesh heightMapMesh = RaylibMeshUtils.HeightMap(heightMapImg, new Vector3(3.0f, 1.0f, 3.0f));
        heightMapImg.Unload();

        Image cubicMapImg = RaylibImageUtils.Checked(16, 16, 1, 1, RaylibColorUtils.White, RaylibColorUtils.Black);
        Mesh cubicMapMesh = RaylibMeshUtils.CubicMap(cubicMapImg, new Vector3(0.2f, 0.2f, 0.2f));
        cubicMapImg.Unload();

        // --- Generate Primitive Grid Data ---
        var meshData = new (SelectedEntity Type, Mesh Mesh, Vector3 Pos, Color Col)[]
        {
            // Row 1 (Back)
            (SelectedEntity.Cube, RaylibMeshUtils.Cube(1.5f, 1.5f, 1.5f), new Vector3(-4.5f, 0, -4.5f), RaylibColorUtils.White),
            (SelectedEntity.Sphere, RaylibMeshUtils.Sphere(1.0f, 32, 32), new Vector3(-1.5f, 0, -4.5f), RaylibColorUtils.Red),
            (SelectedEntity.Torus, RaylibMeshUtils.Torus(0.6f, 1.2f, 16, 32), new Vector3(1.5f, 0, -4.5f), RaylibColorUtils.Blue),
            (SelectedEntity.Cone, RaylibMeshUtils.Cone(1.0f, 2.0f, 32), new Vector3(4.5f, 0, -4.5f), RaylibColorUtils.Green),
            
            // Row 2 (Middle-Back)
            (SelectedEntity.Cylinder, RaylibMeshUtils.Cylinder(1.0f, 2.0f, 32), new Vector3(-4.5f, 0, -1.5f), RaylibColorUtils.Yellow),
            (SelectedEntity.HemiSphere, RaylibMeshUtils.HemiSphere(1.0f, 16, 32), new Vector3(-1.5f, 0, -1.5f), RaylibColorUtils.Orange),
            (SelectedEntity.TrefoilKnot, RaylibMeshUtils.TrefoilKnot(0.5f, 1.0f, 16, 64), new Vector3(1.5f, 0, -1.5f), RaylibColorUtils.Purple),
            (SelectedEntity.Rectangle, RaylibMeshUtils.Rectangle(2.0f, 2.0f, 2, 2), new Vector3(4.5f, 0, -1.5f), RaylibColorUtils.Magenta),
            
            // Row 3 (Middle-Front)
            (SelectedEntity.RegularPolygon, RaylibMeshUtils.RegularPolygon(6, 1.5f), new Vector3(-4.5f, 0, 1.5f), RaylibColorUtils.Brown),
            (SelectedEntity.Capsule, RaylibMeshUtils.Capsule(0.5f, 2.0f, 16, 16), new Vector3(-1.5f, 0, 1.5f), RaylibColorUtils.Beige),
            (SelectedEntity.TorusKnot, RaylibMeshUtils.TorusKnot(0.8f, 0.25f, 64, 16, 2, 3), new Vector3(1.5f, 0, 1.5f), RaylibColorUtils.Lime),
            (SelectedEntity.HeightMap, heightMapMesh, new Vector3(4.5f, -0.5f, 1.5f), RaylibColorUtils.Gold),
            
            // Row 4 (Front)
            (SelectedEntity.CubicMap, cubicMapMesh, new Vector3(0.0f, 0, 4.5f), RaylibColorUtils.Pink)
        };

        // --- Construct Scene Items Loop ---
        List<SceneItem> sceneItems = new List<SceneItem>();

        foreach (var data in meshData)
        {
            var mesh = data.Mesh;
            Model model = mesh.LoadModel();
            Material mat = RaylibMaterialUtils.LoadDefault();
            
            // Assign the shader to the material using the parameter set[cite: 4]
            phongShaderParams.AssignToMaterial(ref mat);
            
            // Apply checkered texture primarily to the Cube just as an example
            if (data.Type == SelectedEntity.Cube)
            {
                mat.SetTexture(MaterialMapIndex.Diffuse, checkeredTexture);
            }
            
            model.Materials[0] = mat;
            
            sceneItems.Add(new SceneItem
            {
                Type = data.Type,
                Mesh = data.Mesh,
                Model = model,
                Position = data.Pos,
                BaseColor = data.Col
            });
        }

        SelectedEntity currentSelection = SelectedEntity.None;

        while (!RaylibWindowUtils.ShouldClose())
        {
            camera.Update(CameraMode.Orbital);
            
            // Update the view position via the parameter set[cite: 5]
            phongShaderParams.SetViewPos(camera.Position);

            // --- MOUSE PICKING LOGIC ---
            if (MouseButton.Left.IsPressed())
            {
                currentSelection = SelectedEntity.None;
                Ray ray = camera.GetScreenToWorldRay(RaylibInputUtils.GetMousePosition());
                float closestDistance = float.MaxValue;

                // With custom RayMesh, we can universally check against ALL complex generated objects!
                foreach (var item in sceneItems)
                {
                    Matrix4x4 transform = Matrix4x4.CreateTranslation(item.Position);
                    RayCollision hit = RaylibCollisionUtils.RayMesh(ray, item.Mesh, transform);

                    if (hit.Hit && hit.Distance < closestDistance)
                    {
                        currentSelection = item.Type;
                        closestDistance = hit.Distance;
                    }
                }
            }

            RaylibDraw.Begin();
            RaylibDraw.ClearBackground(RaylibColorUtils.DarkGray);
            
            camera.BeginDrawing();

            // Set all models to use a unified balanced Blinn-Phong material setting[cite: 5]
            phongShaderParams.SetKValues(
                new Vector3(0.15f, 0.15f, 0.15f), 
                new Vector3(0.85f, 0.85f, 0.85f), 
                new Vector3(0.9f, 0.9f, 0.9f), 
                32.0f
            );
            
            // Apply parameters to the GPU before drawing the meshes[cite: 4]
            phongShaderParams.ApplyShaderParameters();
            
            foreach (var item in sceneItems)
            {
                RaylibDraw3D.Model(item.Model, item.Position, 1.0f, item.BaseColor);
            }

            // --- DRAW WIREFRAME HIGHLIGHT ---
            if (currentSelection != SelectedEntity.None)
            {
                var activeItem = sceneItems.Find(x => x.Type == currentSelection);
                if (activeItem != null)
                {
                    // By fetching the underlying Mesh bounds and offsetting by world pos, 
                    // this dynamically boxes any selected shape dynamically!
                    var activeMesh = activeItem.Mesh;
                    BoundingBox box = activeMesh.GetBoundingBox();
                    float padding = 0.08f;
                    
                    box.Min += activeItem.Position - new Vector3(padding);
                    box.Max += activeItem.Position + new Vector3(padding);
                    
                    RaylibDraw3D.BoundingBox(box, RaylibColorUtils.Green);
                }
            }

            // Draw light representation & grid
            RaylibDraw3D.Sphere(lightPosition, 0.2f, RaylibColorUtils.Yellow);
            RaylibDraw3D.Grid(20, 1.0f);

            camera.EndDrawing();

            RaylibDraw.Fps(10, 10);
            RaylibDraw.Text("Raylib-cs 3D Scene - All Primitives (Universal Collision)", 10, 40, 20, RaylibColorUtils.RayWhite);
            RaylibDraw.Text($"Selected: {currentSelection}", 10, 70, 20, RaylibColorUtils.Green);

            RaylibDraw.End();
        }

        // Cleanup resources
        phongShader.Dispose();
        checkeredTexture.Unload();
        foreach (var item in sceneItems)
        {
            var model = item.Model;
            model.Unload();
        }
        RaylibWindowUtils.Close();
    }
    
    public static void Example2()
    {
        const int screenWidth = 1280;
        const int screenHeight = 720;
        
        // --- 1. Application Initialization ---
        using var app = new RaylibAppComposer()
            .WithWindow(screenWidth, screenHeight, "Raylib 3D Scene - All Primitives")
            .WithTargetFps(60)
            .WithBackgroundColor(RaylibColorUtils.DarkGray)
            .Compose();

        // Pulled the camera further back and up to oversee the grid
        Camera3D camera = new Camera3D()
        {
            Position = new Vector3(0.0f, 10.0f, 14.0f),
            Target = new Vector3(0.0f, 0.0f, 0.0f),
            Up = new Vector3(0.0f, 1.0f, 0.0f),
            FovY = 45.0f,
            Projection = CameraProjection.Perspective
        };

        Vector3 lightPosition = new Vector3(8.0f, 8.0f, 8.0f);

        // Load the shader and create a parameter set to handle uniforms
        var phongShader = new RaylibPhongShader();
        var phongShaderParams = phongShader.CreateParameterSet();
        phongShaderParams.SetLightPos(lightPosition);
        
        // --- 2. Generate Base Textures & Images ---
        Texture2D checkeredTexture = RaylibTextureUtils.Checked(256, 256, 32, 32, RaylibColorUtils.RayWhite, RaylibColorUtils.Gray);

        Image heightMapImg = RaylibImageUtils.PerlinNoise(64, 64, 0, 0, 4.0f);
        Mesh heightMapMesh = RaylibMeshUtils.HeightMap(heightMapImg, new Vector3(3.0f, 1.0f, 3.0f));
        heightMapImg.Unload();

        Image cubicMapImg = RaylibImageUtils.Checked(16, 16, 1, 1, RaylibColorUtils.White, RaylibColorUtils.Black);
        Mesh cubicMapMesh = RaylibMeshUtils.CubicMap(cubicMapImg, new Vector3(0.2f, 0.2f, 0.2f));
        cubicMapImg.Unload();

        // --- 3. Generate Primitive Grid Data ---
        var meshData = new (SelectedEntity Type, Mesh Mesh, Vector3 Pos, Color Col)[]
        {
            // Row 1 (Back)
            (SelectedEntity.Cube, RaylibMeshUtils.Cube(1.5f, 1.5f, 1.5f), new Vector3(-4.5f, 0, -4.5f), RaylibColorUtils.White),
            (SelectedEntity.Sphere, RaylibMeshUtils.Sphere(1.0f, 32, 32), new Vector3(-1.5f, 0, -4.5f), RaylibColorUtils.Red),
            (SelectedEntity.Torus, RaylibMeshUtils.Torus(0.6f, 1.2f, 16, 32), new Vector3(1.5f, 0, -4.5f), RaylibColorUtils.Blue),
            (SelectedEntity.Cone, RaylibMeshUtils.Cone(1.0f, 2.0f, 32), new Vector3(4.5f, 0, -4.5f), RaylibColorUtils.Green),
            
            // Row 2 (Middle-Back)
            (SelectedEntity.Cylinder, RaylibMeshUtils.Cylinder(1.0f, 2.0f, 32), new Vector3(-4.5f, 0, -1.5f), RaylibColorUtils.Yellow),
            (SelectedEntity.HemiSphere, RaylibMeshUtils.HemiSphere(1.0f, 16, 32), new Vector3(-1.5f, 0, -1.5f), RaylibColorUtils.Orange),
            (SelectedEntity.TrefoilKnot, RaylibMeshUtils.TrefoilKnot(0.5f, 1.0f, 16, 64), new Vector3(1.5f, 0, -1.5f), RaylibColorUtils.Purple),
            (SelectedEntity.Rectangle, RaylibMeshUtils.Rectangle(2.0f, 2.0f, 2, 2), new Vector3(4.5f, 0, -1.5f), RaylibColorUtils.Magenta),
            
            // Row 3 (Middle-Front)
            (SelectedEntity.RegularPolygon, RaylibMeshUtils.RegularPolygon(6, 1.5f), new Vector3(-4.5f, 0, 1.5f), RaylibColorUtils.Brown),
            (SelectedEntity.Capsule, RaylibMeshUtils.Capsule(0.5f, 2.0f, 16, 16), new Vector3(-1.5f, 0, 1.5f), RaylibColorUtils.Beige),
            (SelectedEntity.TorusKnot, RaylibMeshUtils.TorusKnot(0.8f, 0.25f, 64, 16, 2, 3), new Vector3(1.5f, 0, 1.5f), RaylibColorUtils.Lime),
            (SelectedEntity.HeightMap, heightMapMesh, new Vector3(4.5f, -0.5f, 1.5f), RaylibColorUtils.Gold),
            
            // Row 4 (Front)
            (SelectedEntity.CubicMap, cubicMapMesh, new Vector3(0.0f, 0, 4.5f), RaylibColorUtils.Pink)
        };

        // --- 4. Construct Scene Items Loop ---
        List<SceneItem> sceneItems = new List<SceneItem>();

        foreach (var data in meshData)
        {
            var mesh = data.Mesh;
            Model model = mesh.LoadModel();
            Material mat = RaylibMaterialUtils.LoadDefault();
            
            // Bind the shader via the parameter set
            phongShaderParams.AssignToMaterial(ref mat);
            
            // Apply checkered texture primarily to the Cube just as an example
            if (data.Type == SelectedEntity.Cube)
            {
                mat.SetTexture(MaterialMapIndex.Diffuse, checkeredTexture);
            }
            
            model.Materials[0] = mat;
            
            sceneItems.Add(new SceneItem
            {
                Type = data.Type,
                Mesh = data.Mesh,
                Model = model,
                Position = data.Pos,
                BaseColor = data.Col
            });
        }

        SelectedEntity currentSelection = SelectedEntity.None;

        // --- 6. Execution ---
        app.Run(OnUpdate, OnDraw);

        // --- 7. Cleanup ---
        phongShader.Dispose();
        checkeredTexture.Unload();
        foreach (var item in sceneItems)
        {
            var model = item.Model;
            model.Unload();
        }

        return;

        // --- 5. Define Lifecycle Steps ---
        void OnUpdate()
        {
            camera.Update(CameraMode.Orbital);
            
            // Ensure the view position is updated on the parameter set
            phongShaderParams.SetViewPos(camera.Position);

            // --- MOUSE PICKING LOGIC ---
            if (MouseButton.Left.IsPressed())
            {
                currentSelection = SelectedEntity.None;
                Ray ray = camera.GetScreenToWorldRay(RaylibInputUtils.GetMousePosition());
                float closestDistance = float.MaxValue;

                // With custom RayMesh, we can universally check against ALL complex generated objects!
                foreach (var item in sceneItems)
                {
                    Matrix4x4 transform = Matrix4x4.CreateTranslation(item.Position);
                    RayCollision hit = RaylibCollisionUtils.RayMesh(ray, item.Mesh, transform);

                    if (hit.Hit && hit.Distance < closestDistance)
                    {
                        currentSelection = item.Type;
                        closestDistance = hit.Distance;
                    }
                }
            }
        }

        void OnDraw()
        {
            camera.BeginDrawing();

            // Setup all models using a unified balanced Blinn-Phong material setting
            phongShaderParams.SetKValues(new Vector3(0.15f, 0.15f, 0.15f), new Vector3(0.85f, 0.85f, 0.85f), new Vector3(0.9f, 0.9f, 0.9f), 32.0f);
            
            // Upload all cached parameters to the GPU immediately before drawing
            phongShaderParams.ApplyShaderParameters();

            foreach (var item in sceneItems)
            {
                RaylibDraw3D.Model(item.Model, item.Position, 1.0f, item.BaseColor);
            }

            // --- DRAW WIREFRAME HIGHLIGHT ---
            if (currentSelection != SelectedEntity.None)
            {
                var activeItem = sceneItems.Find(x => x.Type == currentSelection);
                if (activeItem != null)
                {
                    // By fetching the underlying Mesh bounds and offsetting by world pos, 
                    // this dynamically boxes any selected shape!
                    var activeMesh = activeItem.Mesh;
                    BoundingBox box = activeMesh.GetBoundingBox();
                    float padding = 0.08f;

                    box.Min += activeItem.Position - new Vector3(padding);
                    box.Max += activeItem.Position + new Vector3(padding);

                    RaylibDraw3D.BoundingBox(box, RaylibColorUtils.Green);
                }
            }

            // Draw light representation & grid
            RaylibDraw3D.Sphere(lightPosition, 0.2f, RaylibColorUtils.Yellow);
            RaylibDraw3D.Grid(20, 1.0f);

            camera.EndDrawing();

            RaylibDraw.Fps(10, 10);
            RaylibDraw.Text("Raylib-cs 3D Scene - All Primitives (Universal Collision)", 10, 40, 20, RaylibColorUtils.RayWhite);
            RaylibDraw.Text($"Selected: {currentSelection}", 10, 70, 20, RaylibColorUtils.Green);
        }
    }
    
    public static void Example3()
    {
        const int screenWidth = 1280;
        const int screenHeight = 720;
        
        // --- 1. Application Initialization ---
        // The Run method natively wraps the base drawing scope.
        using var app = new RaylibAppComposer()
            .WithWindow(screenWidth, screenHeight, "Raylib 3D Scene - All Primitives")
            //.WithTargetFps(60)
            .WithBackgroundColor(RaylibColorUtils.DarkGray)
            .Compose();

        // Pulled the camera further back and up to oversee the grid
        // Utilizing the new RaylibCamera3D wrapper and its constructor
        var camera = new RaylibCamera3D(
            new Vector3(0.0f, 10.0f, 14.0f), // Position
            new Vector3(0.0f, 0.0f, 0.0f),   // Target
            new Vector3(0.0f, 1.0f, 0.0f),   // Up
            45.0f,                           // FovY
            CameraProjection.Perspective     // Projection
        );

        Vector3 lightPosition = new Vector3(8.0f, 8.0f, 8.0f);

        // --- NEW: Load the shader via the factory and create its ParameterSet ---
        using var phongShader = RaylibShader.Lighting.Phong();
        var phongShaderParams = phongShader.CreateParameterSet();
        phongShaderParams.SetLightPos(lightPosition);
        
        // --- 2. Generate Base Textures & Images ---
        Texture2D checkeredTexture = RaylibTextureUtils.Checked(256, 256, 32, 32, RaylibColorUtils.RayWhite, RaylibColorUtils.Gray);

        var heightMapImg = RaylibImageUtils.PerlinNoise(64, 64, 0, 0, 4.0f);
        var heightMapMesh = RaylibMeshUtils.HeightMap(heightMapImg, new Vector3(3.0f, 1.0f, 3.0f));
        heightMapImg.Unload();

        var cubicMapImg = RaylibImageUtils.Checked(16, 16, 1, 1, RaylibColorUtils.White, RaylibColorUtils.Black);
        var cubicMapMesh = RaylibMeshUtils.CubicMap(cubicMapImg, new Vector3(0.2f, 0.2f, 0.2f));
        cubicMapImg.Unload();

        // --- 3. Generate Primitive Grid Data ---
        var meshData = new (SelectedEntity Type, Mesh Mesh, Vector3 Pos, Color Col)[]
        {
            // Row 1 (Back)
            (SelectedEntity.Cube, RaylibMeshUtils.Cube(1.5f, 1.5f, 1.5f), new Vector3(-4.5f, 0, -4.5f), RaylibColorUtils.White),
            (SelectedEntity.Sphere, RaylibMeshUtils.Sphere(1.0f, 32, 32), new Vector3(-1.5f, 0, -4.5f), RaylibColorUtils.Red),
            (SelectedEntity.Torus, RaylibMeshUtils.Torus(0.6f, 1.2f, 16, 32), new Vector3(1.5f, 0, -4.5f), RaylibColorUtils.Blue),
            (SelectedEntity.Cone, RaylibMeshUtils.Cone(1.0f, 2.0f, 32), new Vector3(4.5f, 0, -4.5f), RaylibColorUtils.Green),
            
            // Row 2 (Middle-Back)
            (SelectedEntity.Cylinder, RaylibMeshUtils.Cylinder(1.0f, 2.0f, 32), new Vector3(-4.5f, 0, -1.5f), RaylibColorUtils.Yellow),
            (SelectedEntity.HemiSphere, RaylibMeshUtils.HemiSphere(1.0f, 16, 32), new Vector3(-1.5f, 0, -1.5f), RaylibColorUtils.Orange),
            (SelectedEntity.TrefoilKnot, RaylibMeshUtils.TrefoilKnot(0.5f, 1.0f, 16, 64), new Vector3(1.5f, 0, -1.5f), RaylibColorUtils.Purple),
            (SelectedEntity.Rectangle, RaylibMeshUtils.Rectangle(2.0f, 2.0f, 2, 2), new Vector3(4.5f, 0, -1.5f), RaylibColorUtils.Magenta),
            
            // Row 3 (Middle-Front)
            (SelectedEntity.RegularPolygon, RaylibMeshUtils.RegularPolygon(6, 1.5f), new Vector3(-4.5f, 0, 1.5f), RaylibColorUtils.Brown),
            (SelectedEntity.Capsule, RaylibMeshUtils.Capsule(0.5f, 2.0f, 16, 16), new Vector3(-1.5f, 0, 1.5f), RaylibColorUtils.Beige),
            (SelectedEntity.TorusKnot, RaylibMeshUtils.TorusKnot(0.8f, 0.25f, 64, 16, 2, 3), new Vector3(1.5f, 0, 1.5f), RaylibColorUtils.Lime),
            (SelectedEntity.HeightMap, heightMapMesh, new Vector3(4.5f, -0.5f, 1.5f), RaylibColorUtils.Gold),
            
            // Row 4 (Front)
            (SelectedEntity.CubicMap, cubicMapMesh, new Vector3(0.0f, 0, 4.5f), RaylibColorUtils.Pink)
        };

        // --- 4. Construct Scene Items Loop ---
        List<SceneItem> sceneItems = new List<SceneItem>();

        foreach (var data in meshData)
        {
            var mesh = data.Mesh;
            Model model = mesh.LoadModel();
            Material mat = RaylibMaterialUtils.LoadDefault();
            
            // --- NEW: Safely assign the shader to the material struct ---
            phongShaderParams.AssignToMaterial(ref mat);
            
            // Apply checkered texture primarily to the Cube just as an example
            if (data.Type == SelectedEntity.Cube)
            {
                mat.SetTexture(MaterialMapIndex.Diffuse, checkeredTexture);
            }
            
            model.Materials[0] = mat;
            
            sceneItems.Add(new SceneItem
            {
                Type = data.Type,
                Mesh = data.Mesh,
                Model = model,
                Position = data.Pos,
                BaseColor = data.Col
            });
        }

        SelectedEntity currentSelection = SelectedEntity.None;

        // --- 6. Execution ---
        app.Run(OnUpdate, OnDraw);

        // --- 7. Cleanup ---
        // phongShader.Unload(); -> Removed because 'using var' handles disposal automatically at scope exit.
        checkeredTexture.Unload();
        foreach (var item in sceneItems)
        {
            var model = item.Model;
            model.Unload();
        }

        return;

        // --- 5. Define Lifecycle Steps ---
        void OnUpdate()
        {
            // Wrapper successfully routes this straight to the underlying struct
            camera.Update(CameraMode.Orbital);
            
            // --- NEW: Update uniforms through the parameter set ---
            phongShaderParams.SetViewPos(camera.Position);

            // --- MOUSE PICKING LOGIC ---
            if (MouseButton.Left.IsPressed())
            {
                currentSelection = SelectedEntity.None;
                Ray ray = camera.GetScreenToWorldRay(RaylibInputUtils.GetMousePosition());
                float closestDistance = float.MaxValue;

                // With custom RayMesh, we can universally check against ALL complex generated objects!
                foreach (var item in sceneItems)
                {
                    Matrix4x4 transform = Matrix4x4.CreateTranslation(item.Position);
                    RayCollision hit = RaylibCollisionUtils.RayMesh(ray, item.Mesh, transform);

                    if (hit.Hit && hit.Distance < closestDistance)
                    {
                        currentSelection = item.Type;
                        closestDistance = hit.Distance;
                    }
                }
            }
        }

        void OnDraw()
        {
            // Safely wrap the 3D drawing context using the wrapper's built-in block management
            using (camera.BeginDrawing())
            {
                // --- NEW: Set values and apply to GPU before rendering models ---
                phongShaderParams.SetKValues(new Vector3(0.15f, 0.15f, 0.15f), new Vector3(0.85f, 0.85f, 0.85f), new Vector3(0.9f, 0.9f, 0.9f), 32.0f);
                phongShaderParams.ApplyShaderParameters();

                foreach (var item in sceneItems)
                {
                    RaylibDraw3D.Model(item.Model, item.Position, 1.0f, item.BaseColor);
                }

                // --- DRAW WIREFRAME HIGHLIGHT ---
                if (currentSelection != SelectedEntity.None)
                {
                    var activeItem = sceneItems.Find(x => x.Type == currentSelection);
                    if (activeItem != null)
                    {
                        // By fetching the underlying Mesh bounds and offsetting by world pos, 
                        // this dynamically boxes any selected shape!
                        var activeMesh = activeItem.Mesh;
                        BoundingBox box = activeMesh.GetBoundingBox();
                        float padding = 0.08f;

                        box.Min += activeItem.Position - new Vector3(padding);
                        box.Max += activeItem.Position + new Vector3(padding);

                        RaylibDraw3D.BoundingBox(box, RaylibColorUtils.Green);
                    }
                }

                // Draw light representation & grid
                RaylibDraw3D.Sphere(lightPosition, 0.2f, RaylibColorUtils.Yellow);
                RaylibDraw3D.Grid(20, 1.0f);
            } // The context safely disposes here, automatically invoking Camera.EndDrawing()

            // 2D Overlay Rendering (Execution outside the 3D scope)
            RaylibDraw.Fps(10, 10);
            RaylibDraw.Text("Raylib-cs 3D Scene - All Primitives (Universal Collision)", 10, 40, 20, RaylibColorUtils.RayWhite);
            RaylibDraw.Text($"Selected: {currentSelection}", 10, 70, 20, RaylibColorUtils.Green);
        }
    }

    
}