using HelixToolkit.SharpDX.Core;
using HelixToolkit.SharpDX.Core.Cameras;
using HelixToolkit.SharpDX.Core.Model;
using HelixToolkit.SharpDX.Core.Model.Scene;
using SharpDX;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using MapFlags = SharpDX.Direct3D11.MapFlags;

namespace GeometricAlgebraFulcrumLib.Samples.Modeling.Graphics.HelixToolkit
{
    public static class Samples1
    {
        public static void Example1()
        {
            const int width  = 800;
            const int height = 600;

            // 1. EffectsManager owns the D3D11 device & shaders
            var effectsManager = new DefaultEffectsManager();

            // 2. ViewportCore is the headless viewport
            var viewport = new ViewportCore();
            viewport.EffectsManager = effectsManager;

            // 3. Camera
            viewport.CameraCore = new PerspectiveCameraCore
            {
                Position        = new Vector3(5, 5, 5),
                LookDirection   = new Vector3(-5, -5, -5),
                UpDirection     = new Vector3(0, 1, 0),
                FarPlaneDistance = 1000,
                NearPlaneDistance = 0.1f,
                FieldOfView     = 45
            };

            // 4. Scene root - FIXED (Use GroupNode for Core instead of WPF's SceneNodeGroupModel3D)
            var sceneRoot = new GroupNode();
            viewport.Items.AddChildNode(sceneRoot);

            // 5. Geometry — Sphere
            var meshBuilder = new MeshBuilder(true, true);
            meshBuilder.AddSphere(new Vector3(0, 1, 0), 1.0, 32, 32);
            var sphereGeometry = meshBuilder.ToMeshGeometry3D();

            // 6. Material — Phong
            var sphereMaterial = new PhongMaterialCore
            {
                AmbientColor      = new Color4(0.1f, 0.1f, 0.1f, 1.0f),
                DiffuseColor      = new Color4(0.8f, 0.2f, 0.2f, 1.0f),
                SpecularColor     = new Color4(1.0f, 1.0f, 1.0f, 1.0f),
                SpecularShininess = 64f
            };

            // 7. Mesh node
            var sphereNode = new MeshNode
            {
                Geometry = sphereGeometry,
                Material = sphereMaterial
            };
            sceneRoot.AddChildNode(sphereNode);

            // 8. Ground plane
            var groundBuilder = new MeshBuilder(true, true);
            groundBuilder.AddBox(new Vector3(0, -0.5f, 0), 10, 1, 10);
            var groundGeometry = groundBuilder.ToMeshGeometry3D();
            var groundMaterial = new PhongMaterialCore
            {
                DiffuseColor = new Color4(0.4f, 0.4f, 0.4f, 1.0f)
            };
            var groundNode = new MeshNode
            {
                Geometry = groundGeometry,
                Material = groundMaterial
            };
            sceneRoot.AddChildNode(groundNode);

            // 9. Lighting
            var dirLight = new DirectionalLightNode
            {
                Direction = new Vector3(-1, -2, -1),
                Color     = new Color4(1.0f, 1.0f, 0.95f, 1.0f)
            };
            sceneRoot.AddChildNode(dirLight);

            var ambientLight = new AmbientLightNode
            {
                Color = new Color4(0.3f, 0.3f, 0.3f, 1.0f)
            };
            sceneRoot.AddChildNode(ambientLight);

            // 10. Render - Explicitly start D3D for headless rendering
            viewport.RenderHost.StartD3D(width, height);
            viewport.RenderHost.UpdateAndRender();       // update scene graph transforms & execute D3D11 frame

            // 11. Read back the GPU color buffer to CPU - FIXED (Cast Resource from ColorBuffer)
            var renderTexture = (Texture2D)viewport.RenderHost.RenderBuffer.ColorBuffer.Resource;

            var stagingDesc = new Texture2DDescription
            {
                Width      = width,
                Height     = height,
                MipLevels  = 1,
                ArraySize  = 1,
                Format     = Format.B8G8R8A8_UNorm,
                SampleDescription = new SampleDescription(1, 0),
                Usage      = ResourceUsage.Staging,
                BindFlags  = BindFlags.None,
                CpuAccessFlags = CpuAccessFlags.Read,
                OptionFlags= ResourceOptionFlags.None
            };

            var device = effectsManager.Device;
            var stagingTexture = new Texture2D(device, stagingDesc);

            device.ImmediateContext.CopyResource(renderTexture, stagingTexture);

            var dataBox = device.ImmediateContext.MapSubresource(
                stagingTexture, 0, MapMode.Read, MapFlags.None);
            
            // 12. Save to PNG via SixLabors.ImageSharp (Zero-Copy with GPU Row Stride Handling)
            unsafe
            {
                // Create a read-only span pointing directly to the mapped GPU memory
                var dataSpan = new ReadOnlySpan<byte>((void*)dataBox.DataPointer, height * dataBox.RowPitch);
                
                // Using the modern stride-aware API to construct the image safely
                using var image = Image.LoadPixelData<Bgra32>(dataSpan, width, height, dataBox.RowPitch);
                image.SaveAsPng(@"D:\helix_output.png");
            }
            
            device.ImmediateContext.UnmapSubresource(stagingTexture, 0);

            // 13. Cleanup
            viewport.RenderHost.StopRendering(); // Halts any internal render loops
            viewport.RenderHost.EndD3D();        // Releases the Direct3D resources initialized by StartD3D()
            viewport.Dispose();                  // Disposes of the headless viewport

            stagingTexture.Dispose();
            effectsManager.Dispose();

            Console.WriteLine("Saved: helix_output.png");
        }
    }
}