//using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host;
//using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;

//namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core
//{
//    public static class Samples
//    {
//        // Replace in GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core.Samples
//        public static void Example1()
//        {
//            const int width = 1280;
//            const int height = 720;
//            const int frames = 100;
//            const string outDir = "frames";
//            Directory.CreateDirectory(outDir);

//            DummyGaScene gaScene = new DummyGaScene();
//            using GpuRayTracer tracer = new GpuRayTracer(width, height);
//            GpuSceneData sceneData = GpuSceneExporter.ExportFromGa(gaScene);
//            tracer.UploadScene(sceneData);

//            for (int frame = 0; frame < frames; frame++)
//            {
//                gaScene.Step(0.016f);
//                if (gaScene.GeometryChanged)
//                {
//                    sceneData = GpuSceneExporter.ExportFromGa(gaScene);
//                    tracer.UploadScene(sceneData);
//                }

//                float angle = frame * 0.02f;
        
//                // FIX: Use the factory method instead of invalid struct initialization
//                GpuCamera cam = GpuCamera.CreateCamera(
//                    origin: new GpuFloat32Vector3(5 * GpuFloat32.Sin(angle), 3, 5 * GpuFloat32.Cos(angle)),
//                    lookAt: GpuFloat32Vector3.Zero,
//                    up: GpuFloat32Vector3.UnitY,
//                    fov: 45.0f,
//                    aspect: (float)width / height,
//                    aperture: 0.0f,
//                    focusDist: 5.0f,
//                    orthographic: false
//                );

//                string path = Path.Combine(outDir, $"frame_{frame:D5}.png");

//                // FIX: Change frameIndex: 0 to frameIndex: frame
//                tracer.RenderFrame(cam, samplesPerPixel: 16, maxDepth: 6, frameIndex: frame, outputPath: path);
//                Console.WriteLine($"Frame {frame+1}/{frames} done.");
//            }

//            Console.WriteLine("All frames rendered.");
//        }
//    }
//}