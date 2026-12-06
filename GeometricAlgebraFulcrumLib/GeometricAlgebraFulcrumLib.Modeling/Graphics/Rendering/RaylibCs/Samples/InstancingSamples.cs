using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Engine;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Samples;

public static class InstancingSamples
{
    public static void Example1()
    {
        // 1. Initialize Window and OpenGL Context
        Raylib.InitWindow(1280, 720, "RaylibRenderEngine - Massive Instancing Test");
        //Raylib.SetTargetFPS(144);

        // 2. Initialize the Optimized Render Engine
        using var engine = new RaylibRenderEngine();

        // 3. Setup Scene Camera
        Camera3D camera = new Camera3D
        {
            Position = new Vector3(0.0f, 40.0f, 60.0f),
            Target = Vector3.Zero,
            Up = Vector3.UnitY,
            FovY = 45.0f,
            Projection = CameraProjection.Perspective
        };

        // 4. Load Base Assets (Mesh & Phong Material)
        Mesh cubeMesh = Raylib.GenMeshCube(1.0f, 1.0f, 1.0f);
        
        var phongShader = new RaylibPhongShader();
        var material = new RaylibPhongMaterial(phongShader)
        {
            Kd = new Vector3(0.8f, 0.8f, 0.8f),
            Ks = new Vector3(0.5f),
            Kn = 32.0f
        };

        // 5. Generate a Massive Grid of Render Nodes (50 x 4 x 50 = 10,000 instances)
        int countX = 50;
        int countZ = 50;
        int countY = 4;
        float spacing = 1.5f;

        List<RaylibRenderNode> nodes = new(countX * countY * countZ);

        float offsetX = (countX * spacing) / 2.0f;
        float offsetZ = (countZ * spacing) / 2.0f;

        for (int x = 0; x < countX; x++)
        {
            for (int y = 0; y < countY; y++)
            {
                for (int z = 0; z < countZ; z++)
                {
                    Vector3 position = new Vector3(
                        (x * spacing) - offsetX,
                        y * spacing,
                        (z * spacing) - offsetZ
                    );

                    // Pre-calculate exact world bounds for built-in Frustum Culling
                    BoundingBox worldBounds = new BoundingBox(
                        position - new Vector3(0.5f),
                        position + new Vector3(0.5f)
                    );

                    var node = new RaylibRenderNode
                    {
                        Mesh = cubeMesh,
                        Material = material,
                        Transform = Matrix4x4.CreateTranslation(position),
                        BaseColor = new Color((byte)(x * 5), (byte)(y * 50), (byte)(z * 5), (byte)255), // Color.Beige,  
                        WorldBounds = worldBounds,
                        IsVisible = true,
                        IsTransparent = false
                    };

                    nodes.Add(node);
                }
            }
        }

        float angle = 0.0f;

        // 6. Main Render Loop
        while (!Raylib.WindowShouldClose())
        {
            // Dynamically rotate the camera around the grid to test Frustum Culling performance
            angle += 0.005f;
            camera.Position = new Vector3(
                MathF.Cos(angle) * 65.0f,
                35.0f,
                MathF.Sin(angle) * 65.0f
            );

            // Submit all active nodes to the engine queue each frame
            for (int i = 0; i < nodes.Count; i++)
            {
                engine.Submit(nodes[i]);
            }

            // Begin Frame Rendering
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.DarkGray);

            // Execute Engine Pipeline (Culling, Batching, Sorting, Drawing, Post-Processing)
            engine.Draw(camera);

            // Draw Real-time Performance HUD Overlays
            Raylib.DrawText($"Total Instances Submitted: {nodes.Count:N0}", 20, 20, 20, Color.RayWhite);
            Raylib.DrawFPS(20, 50);

            Raylib.EndDrawing();
        }

        // 7. Cleanup Resources
        Raylib.UnloadMesh(cubeMesh);
        Raylib.CloseWindow();
    }
}