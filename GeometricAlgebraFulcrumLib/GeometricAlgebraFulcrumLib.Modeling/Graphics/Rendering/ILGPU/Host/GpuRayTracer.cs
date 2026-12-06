using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Kernels;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Primitives;
using GeometricAlgebraFulcrumLib.Utilities.Structures.Gpu;
using ILGPU;
using ILGPU.Runtime;
using SkiaSharp;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host
{
    public class GpuRayTracer : IDisposable
    {
        private Context _context;
        private Accelerator _accelerator;
        private Action<Index2D, ArrayView<GpuFloat32Vector3>, GpuSceneBufferViews, GpuRenderParameters> _kernel;

        private MemoryBuffer1D<GpuFloat32Vector3, Stride1D.Dense> _frameBuffer;

        // Scene buffers
        private MemoryBuffer1D<GpuInstance, Stride1D.Dense>? _instanceBuffer;
        private MemoryBuffer1D<GpuBvhNode, Stride1D.Dense>? _bvhBuffer;
        private MemoryBuffer1D<GpuSphereData, Stride1D.Dense>? _sphereBuffer;
        private MemoryBuffer1D<GpuBoxData, Stride1D.Dense>? _boxBuffer;
        private MemoryBuffer1D<GpuPlaneData, Stride1D.Dense>? _planeBuffer;
        private MemoryBuffer1D<GpuTriangleData, Stride1D.Dense>? _triBuffer;
        private MemoryBuffer1D<GpuDiskData, Stride1D.Dense>? _diskBuffer;
        private MemoryBuffer1D<GpuCylinderData, Stride1D.Dense>? _cylBuffer;
        private MemoryBuffer1D<GpuConeData, Stride1D.Dense>? _coneBuffer;
        private MemoryBuffer1D<GpuEllipsoidData, Stride1D.Dense>? _ellipsoidBuffer;
        private MemoryBuffer1D<GpuCapsuleData, Stride1D.Dense>? _capsuleBuffer;
        private MemoryBuffer1D<GpuQuadData, Stride1D.Dense>? _quadBuffer;
        private MemoryBuffer1D<GpuRingData, Stride1D.Dense>? _ringBuffer;
        private MemoryBuffer1D<GpuSdfNode, Stride1D.Dense>? _sdfBuffer;
        private MemoryBuffer1D<GpuMaterial, Stride1D.Dense>? _matBuffer;
        private MemoryBuffer1D<GpuLight, Stride1D.Dense>? _lightBuffer;

        public GpuTextureManager Textures { get; }

        public int Width { get; }

        public int Height { get; }


        public GpuRayTracer(int width, int height)
        {
            Width = width;
            Height = height;

            _context = Context.Create(builder => builder.Default().EnableAlgorithms());

            // Prefer CUDA, fallback to CPU
            var targetDevice = _context.Devices.FirstOrDefault(d => d.AcceleratorType == AcceleratorType.Cuda)
                ?? _context.Devices.FirstOrDefault(d => d.AcceleratorType == AcceleratorType.CPU);

            if (targetDevice == null)
                throw new NotSupportedException("No supported CUDA or CPU device found.");

            _accelerator = targetDevice.CreateAccelerator(_context);
            Console.WriteLine($"[GpuRayTracer] Using: {_accelerator.Name} [{_accelerator.AcceleratorType}]");

            // Compile kernel
            _kernel = _accelerator.LoadAutoGroupedStreamKernel<
                Index2D, ArrayView<GpuFloat32Vector3>, GpuSceneBufferViews, GpuRenderParameters>(
                GpuRenderKernel.MainRenderKernel);

            _frameBuffer = _accelerator.Allocate1D<GpuFloat32Vector3>(width * height);
            Textures = new GpuTextureManager(_accelerator);
        }

        public void UploadScene(GpuSceneData scene)
        {
            ReallocateAndCopy(ref _instanceBuffer, scene.Instances);
            ReallocateAndCopy(ref _bvhBuffer, scene.BVHNodes);
            ReallocateAndCopy(ref _sphereBuffer, scene.Spheres);
            ReallocateAndCopy(ref _boxBuffer, scene.Boxes);
            ReallocateAndCopy(ref _planeBuffer, scene.Planes);
            ReallocateAndCopy(ref _triBuffer, scene.Triangles);
            ReallocateAndCopy(ref _diskBuffer, scene.Disks);
            ReallocateAndCopy(ref _cylBuffer, scene.Cylinders);
            ReallocateAndCopy(ref _coneBuffer, scene.Cones);
            ReallocateAndCopy(ref _ellipsoidBuffer, scene.Ellipsoids);
            ReallocateAndCopy(ref _capsuleBuffer, scene.Capsules);
            ReallocateAndCopy(ref _quadBuffer, scene.Quads);
            ReallocateAndCopy(ref _ringBuffer, scene.Rings);
            ReallocateAndCopy(ref _sdfBuffer, scene.SdfNodes);
            ReallocateAndCopy(ref _matBuffer, scene.Materials);
            ReallocateAndCopy(ref _lightBuffer, scene.Lights);

            // Upload textures if any were added
            Textures.UploadToGpu();
        }

        private void ReallocateAndCopy<T>(ref MemoryBuffer1D<T, Stride1D.Dense>? buffer, T[]? data) where T : unmanaged
        {
            if (data == null || data.Length == 0)
            {
                buffer?.Dispose();
                buffer = null;
                return;
            }

            if (buffer == null || buffer.Length != data.Length)
            {
                buffer?.Dispose();
                buffer = _accelerator.Allocate1D<T>(data.Length);
            }
            buffer.CopyFromCPU(data);
        }

        public void RenderFrame(GpuCamera camera, int samplesPerPixel, int maxDepth, int frameIndex, string outputPath)
        {
            var sceneViews = new GpuSceneBufferViews
            {
                Instances = _instanceBuffer?.View ?? default,
                BvhNodes = _bvhBuffer?.View ?? default,
                Spheres = _sphereBuffer?.View ?? default,
                Ellipsoids = _ellipsoidBuffer?.View ?? default,
                Capsules = _capsuleBuffer?.View ?? default,
                Boxes = _boxBuffer?.View ?? default,
                Planes = _planeBuffer?.View ?? default,
                Triangles = _triBuffer?.View ?? default,
                Quads = _quadBuffer?.View ?? default,
                Disks = _diskBuffer?.View ?? default,
                Rings = _ringBuffer?.View ?? default,
                Cylinders = _cylBuffer?.View ?? default,
                Cones = _coneBuffer?.View ?? default,
                SdfNodes = _sdfBuffer?.View ?? default,
                Materials = _matBuffer?.View ?? default,
                Lights = _lightBuffer?.View ?? default,
                TextureAtlas = Textures.AtlasView,
                TextureInfos = Textures.InfoView
            };

            var renderParams = new GpuRenderParameters
            {
                Camera = camera,
                Width = Width,
                Height = Height,
                SamplesPerPixel = samplesPerPixel,
                MaxDepth = maxDepth,
                FrameIndex = frameIndex,

                // If BVH nodes exist, use BVH. Otherwise, use Linear.
                UseBvh = sceneViews.BvhNodes.IntLength > 0 ? GpuInt32.True : GpuInt32.False
            };

            _kernel(new Index2D(Width, Height), _frameBuffer.View, sceneViews, renderParams);
            _accelerator.Synchronize();

            var pixels = _frameBuffer.GetAsArray1D();
            SavePng(pixels, outputPath);
        }

        private void SavePng(GpuFloat32Vector3[] pixels, string path)
        {
            using SKBitmap bitmap = new SKBitmap(Width, Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
            IntPtr ptr = bitmap.GetPixels();
            unsafe
            {
                byte* p = (byte*)ptr;
                for (int i = 0; i < pixels.Length; i++)
                {
                    int x = i % Width;
                    int y = i / Width;
                    int offset = ((Height - 1 - y) * Width + x) * 4;

                    // Clamp and convert
                    float r = Math.Clamp(pixels[i].X, 0, 1);
                    float g = Math.Clamp(pixels[i].Y, 0, 1);
                    float b = Math.Clamp(pixels[i].Z, 0, 1);

                    p[offset + 0] = (byte)(r * 255.99f);
                    p[offset + 1] = (byte)(g * 255.99f);
                    p[offset + 2] = (byte)(b * 255.99f);
                    p[offset + 3] = 255;
                }
            }

            File.Delete(path);
            using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            using var stream = File.OpenWrite(path);
            data.SaveTo(stream);
        }

        public void Dispose()
        {
            _frameBuffer?.Dispose();
            _instanceBuffer?.Dispose();
            _bvhBuffer?.Dispose();
            _sphereBuffer?.Dispose();
            _boxBuffer?.Dispose();
            _planeBuffer?.Dispose();
            _triBuffer?.Dispose();
            _diskBuffer?.Dispose();
            _cylBuffer?.Dispose();
            _coneBuffer?.Dispose();
            _ellipsoidBuffer?.Dispose();
            _capsuleBuffer?.Dispose();
            _quadBuffer?.Dispose();
            _ringBuffer?.Dispose();
            _sdfBuffer?.Dispose();
            _matBuffer?.Dispose();
            _lightBuffer?.Dispose();
            Textures?.Dispose();
            _accelerator?.Dispose();
            _context?.Dispose();
        }
    }
}