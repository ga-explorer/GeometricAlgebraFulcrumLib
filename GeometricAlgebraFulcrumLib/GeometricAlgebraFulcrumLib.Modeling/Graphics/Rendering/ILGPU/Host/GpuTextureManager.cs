using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Core;
using ILGPU;
using ILGPU.Runtime;
using SkiaSharp;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.ILGPU.Host
{
    /// <summary>
    /// Manages GPU textures as a single atlas buffer for efficient ILGPU access.
    /// Avoids individual texture allocations by packing all textures into one buffer.
    /// </summary>
    public class GpuTextureManager(Accelerator accelerator) : IDisposable
    {
        private readonly Accelerator _accelerator = accelerator ?? throw new ArgumentNullException(nameof(accelerator));
        private readonly List<GpuTextureData> _textureInfos = [];
        private readonly List<byte> _atlasData = [];
        private readonly Dictionary<string, int> _textureIndexMap = new Dictionary<string, int>();

        private MemoryBuffer1D<byte, Stride1D.Dense>? _atlasBuffer;
        private MemoryBuffer1D<GpuTextureData, Stride1D.Dense>? _infoBuffer;
        private bool _isDirty = true;

        public int TextureCount => _textureInfos.Count;
        public ArrayView<byte> AtlasView => _atlasBuffer?.View ?? default;
        public ArrayView<GpuTextureData> InfoView => _infoBuffer?.View ?? default;

        /// <summary>
        /// Load a texture from file path. Returns texture index for material assignment.
        /// </summary>
        public int LoadTexture(string filePath, float scaleX = 1.0f, float scaleY = 1.0f, int wrapMode = 0)
        {
            if (_textureIndexMap.TryGetValue(filePath, out int existingIndex))
                return existingIndex;

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Texture not found: {filePath}");

            using SKBitmap bitmap = SKBitmap.Decode(filePath);
            if (bitmap == null)
                throw new InvalidOperationException($"Failed to decode texture: {filePath}");

            return AddTexture(bitmap, Path.GetFileName(filePath), scaleX, scaleY, wrapMode);
        }

        /// <summary>
        /// Load texture from stream (useful for embedded resources).
        /// </summary>
        public int LoadTexture(Stream stream, string name, float scaleX = 1.0f, float scaleY = 1.0f, int wrapMode = 0)
        {
            if (_textureIndexMap.TryGetValue(name, out int existingIndex))
                return existingIndex;

            using SKBitmap bitmap = SKBitmap.Decode(stream);
            if (bitmap == null)
                throw new InvalidOperationException($"Failed to decode texture from stream: {name}");

            return AddTexture(bitmap, name, scaleX, scaleY, wrapMode);
        }

        /// <summary>
        /// Create a procedural texture (checkerboard, noise, gradient) on CPU.
        /// </summary>
        public int CreateProceduralTexture(
            int width, 
            int height, 
            int channels,
            Func<int, int, byte[]> pixelGenerator,
            string name = "procedural",
            float scaleX = 1.0f, 
            float scaleY = 1.0f)
        {
            if (_textureIndexMap.TryGetValue(name, out int existingIndex))
                return existingIndex;

            byte[] pixelData = new byte[width * height * channels];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    byte[] pixel = pixelGenerator(x, y);
                    int idx = (y * width + x) * channels;
                    for (int c = 0; c < channels && c < pixel.Length; c++)
                        pixelData[idx + c] = pixel[c];
                }
            }

            return AddRawTexture(pixelData, width, height, channels, name, scaleX, scaleY, 0);
        }

        /// <summary>
        /// Create a simple checkerboard texture.
        /// </summary>
        public int CreateCheckerboardTexture(int squares = 8, int squareSize = 64, string name = "checkerboard")
        {
            int size = squares * squareSize;
            return CreateProceduralTexture(size, size, 3, (x, y) =>
            {
                bool isWhite = ((x / squareSize) + (y / squareSize)) % 2 == 0;
                byte c = isWhite ? (byte)240 : (byte)40;
                return [c, c, c];
            }, name, squares, squares);
        }

        /// <summary>
        /// Create a noise texture for roughness/bump mapping.
        /// </summary>
        public int CreateNoiseTexture(int width = 256, int height = 256, string name = "noise")
        {
            Random rng = new Random(42);
            return CreateProceduralTexture(width, height, 1, (x, y) =>
            {
                // Simple value noise with bilinear interpolation would be better,
                // but random is sufficient for roughness variation
                float val = (float)rng.NextDouble();
                // Add some coherence by averaging neighbors (simple blur)
                return [(byte)(val * 255)];
            }, name);
        }

        /// <summary>
        /// Create a gradient texture for testing UV mapping.
        /// </summary>
        public int CreateUvDebugTexture(int size = 256, string name = "uv_debug")
        {
            return CreateProceduralTexture(size, size, 3, (x, y) =>
            {
                byte r = (byte)((x / (float)size) * 255);
                byte g = (byte)((y / (float)size) * 255);
                byte b = 128;
                return [r, g, b];
            }, name);
        }

        // =====================================================================
        // Internal helpers
        // =====================================================================

        private int AddTexture(SKBitmap bitmap, string name, float scaleX, float scaleY, int wrapMode)
        {
            // Convert to RGBA8888 if needed
            SKBitmap rgbaBitmap = bitmap.ColorType == SKColorType.Rgba8888 
                ? bitmap 
                : bitmap.Copy(SKColorType.Rgba8888);

            int channels = 4; // RGBA
            int width = rgbaBitmap.Width;
            int height = rgbaBitmap.Height;

            // Extract raw pixel data
            IntPtr ptr = rgbaBitmap.GetPixels();
            byte[] pixelData = new byte[width * height * channels];
            System.Runtime.InteropServices.Marshal.Copy(ptr, pixelData, 0, pixelData.Length);

            // If we copied, dispose the copy
            if (rgbaBitmap != bitmap)
                rgbaBitmap.Dispose();

            return AddRawTexture(pixelData, width, height, channels, name, scaleX, scaleY, wrapMode);
        }

        private int AddRawTexture(byte[] pixelData, int width, int height, int channels, 
            string name, float scaleX, float scaleY, int wrapMode)
        {
            int index = _textureInfos.Count;
            int dataOffset = _atlasData.Count;

            _atlasData.AddRange(pixelData);

            _textureInfos.Add(new GpuTextureData
            {
                Width = width,
                Height = height,
                Channels = channels,
                DataOffset = dataOffset,
                TexScaleX = scaleX,
                TexScaleY = scaleY,
                TexMode = wrapMode
            });

            _textureIndexMap[name] = index;
            _isDirty = true;

            Console.WriteLine($"[TextureManager] Added '{name}' ({width}x{height}, {channels}ch) at index {index}, offset {dataOffset}");
            return index;
        }

        /// <summary>
        /// Upload all textures to GPU. Call after all textures are loaded.
        /// </summary>
        public void UploadToGpu()
        {
            if (!_isDirty) return;
            if (_textureInfos.Count == 0)
            {
                Console.WriteLine("[TextureManager] No textures to upload.");
                return;
            }

            // Dispose old buffers if resizing needed
            _atlasBuffer?.Dispose();
            _infoBuffer?.Dispose();

            // Upload atlas
            byte[] atlasArray = _atlasData.ToArray();
            _atlasBuffer = _accelerator.Allocate1D<byte>(atlasArray.Length);
            _atlasBuffer.CopyFromCPU(atlasArray);

            // Upload info array
            GpuTextureData[] infoArray = _textureInfos.ToArray();
            _infoBuffer = _accelerator.Allocate1D<GpuTextureData>(infoArray.Length);
            _infoBuffer.CopyFromCPU(infoArray);

            _isDirty = false;

            long totalBytes = atlasArray.Length + infoArray.Length * System.Runtime.InteropServices.Marshal.SizeOf<GpuTextureData>();
            Console.WriteLine($"[TextureManager] Uploaded {_textureInfos.Count} textures ({totalBytes / 1024.0 / 1024.0:F2} MB) to GPU.");
        }

        /// <summary>
        /// Get texture index by name, or -1 if not found.
        /// </summary>
        public int GetTextureIndex(string name)
        {
            return _textureIndexMap.TryGetValue(name, out int index) ? index : -1;
        }

        public void Dispose()
        {
            _atlasBuffer?.Dispose();
            _infoBuffer?.Dispose();
        }
    }
}