using System.Numerics;
using Raylib_cs;

//using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Samples.Modeling.Graphics.RaylibCs;

public static unsafe class Samples2
{
    public static void Example2()
    {
        const int width  = 800;
        const int height = 600;

        // Headless: hidden window still provides the GL context
        Raylib_cs.Raylib.SetConfigFlags(ConfigFlags.HiddenWindow);
        Raylib_cs.Raylib.InitWindow(width, height, "Raylib Offscreen");

        // --- Camera ---
        Camera3D camera = new Camera3D
        {
            Position   = new Vector3(5.0f, 5.0f, 5.0f),
            Target     = new Vector3(0.0f, 0.0f, 0.0f),
            Up         = new Vector3(0.0f, 1.0f, 0.0f),
            FovY       = 45.0f,
            Projection = CameraProjection.Perspective
        };

        // --- Render target (color + depth buffer) ---
        RenderTexture2D target = Raylib_cs.Raylib.LoadRenderTexture(width, height);

        // --- Geometry & Material ---
        // Create a sphere mesh and load it as a model
        Mesh sphereMesh = Raylib_cs.Raylib.GenMeshSphere(1.0f, 32, 32);
        Model sphereModel = Raylib_cs.Raylib.LoadModelFromMesh(sphereMesh);

        // Generate a simple procedural checkerboard texture
        Image checkerboard = Raylib_cs.Raylib.GenImageChecked(64, 64, 4, 4, Color.DarkGray, Color.White);
        Texture2D texture = Raylib_cs.Raylib.LoadTextureFromImage(checkerboard);
        Raylib_cs.Raylib.UnloadImage(checkerboard);

        // Apply texture to the model's material (Albedo = Diffuse in PBR)
        Material mat = Raylib_cs.Raylib.LoadMaterialDefault();
        Raylib_cs.Raylib.SetMaterialTexture(ref mat, MaterialMapIndex.Albedo, texture);
        sphereModel.Materials[0] = mat;

        // --- Scene rendering ---
        Raylib_cs.Raylib.BeginTextureMode(target);
        Raylib_cs.Raylib.ClearBackground(new Color(135, 206, 235, 255)); // SkyBlue

        Raylib_cs.Raylib.BeginMode3D(camera);

        // Ground grid
        Raylib_cs.Raylib.DrawGrid(10, 1.0f);

        // Central sphere with custom material
        Raylib_cs.Raylib.DrawModel(sphereModel, new Vector3(0, 1.0f, 0), 1.0f, Color.White);

        // Additional colored primitives
        Raylib_cs.Raylib.DrawCube(new Vector3(-2.0f, 0.5f, 0.0f), 1.0f, 1.0f, 1.0f, Color.Red);
        Raylib_cs.Raylib.DrawCube(new Vector3( 2.0f, 0.5f, 0.0f), 1.0f, 1.0f, 1.0f, Color.Green);
        Raylib_cs.Raylib.DrawCube(new Vector3( 0.0f, 0.5f, -2.0f), 1.0f, 1.0f, 1.0f, Color.Blue);

        Raylib_cs.Raylib.DrawSphere(new Vector3(0.0f, 0.5f, 2.0f), 0.5f, Color.Gold);
        Raylib_cs.Raylib.DrawCylinder(new Vector3(0.0f, 0.5f, 2.0f), 0.3f, 0.3f, 1.0f, 32, Color.Purple);

        Raylib_cs.Raylib.EndMode3D();
        Raylib_cs.Raylib.EndTextureMode();

        // --- Export to PNG ---
        Image image = Raylib_cs.Raylib.LoadImageFromTexture(target.Texture);
        Raylib_cs.Raylib.ExportImage(image, @"D:\raylib_output.png");
        Console.WriteLine("Saved: raylib_output.png");

        // --- Cleanup ---
        Raylib_cs.Raylib.UnloadImage(image);
        Raylib_cs.Raylib.UnloadRenderTexture(target);
        Raylib_cs.Raylib.UnloadTexture(texture);
        Raylib_cs.Raylib.UnloadModel(sphereModel);
        Raylib_cs.Raylib.CloseWindow();
    }
}