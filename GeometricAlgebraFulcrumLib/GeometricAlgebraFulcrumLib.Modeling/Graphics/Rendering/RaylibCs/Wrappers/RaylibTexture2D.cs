using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers
{
    /// <summary>
    /// Safe IDisposable wrapper for Raylib_cs.Texture2D.
    /// Ensures VRAM resources are explicitly released on the main thread.
    /// </summary>
    public record RaylibTexture2D : IDisposable
    {
        #region Static Loading & Generation Methods

        /// <summary>
        /// Load a texture from a file.
        /// </summary>
        public static RaylibTexture2D LoadFromFile(string fileName)
        {
            return new RaylibTexture2D(RaylibTextureUtils.LoadFromFile(fileName));
        }

        /// <summary>
        /// Load a texture from an existing Image object.
        /// </summary>
        public static RaylibTexture2D LoadFromImage(Image image, bool unloadImage = false)
        {
            return new RaylibTexture2D(RaylibTextureUtils.LoadFromImage(image, unloadImage));
        }

        /// <summary>
        /// Load a cubemap texture from an image using the specified layout.
        /// </summary>
        public static RaylibTexture2D LoadFromCubemap(Image image, CubemapLayout layout)
        {
            return new RaylibTexture2D(RaylibTextureUtils.LoadFromCubemap(image, layout));
        }

        public static RaylibTexture2D FromColor(int width, int height, Color color) =>
            new RaylibTexture2D(RaylibTextureUtils.Color(width, height, color));

        public static RaylibTexture2D FromGradientLinear(int width, int height, int direction, Color start, Color end) =>
            new RaylibTexture2D(RaylibTextureUtils.GradientLinear(width, height, direction, start, end));

        public static RaylibTexture2D FromGradientRadial(int width, int height, float density, Color inner, Color outer) =>
            new RaylibTexture2D(RaylibTextureUtils.GradientRadial(width, height, density, inner, outer));

        public static RaylibTexture2D FromGradientSquare(int width, int height, float density, Color inner, Color outer) =>
            new RaylibTexture2D(RaylibTextureUtils.GradientSquare(width, height, density, inner, outer));

        public static RaylibTexture2D FromChecked(int width, int height, int checksX, int checksY, Color color1, Color color2) =>
            new RaylibTexture2D(RaylibTextureUtils.Checked(width, height, checksX, checksY, color1, color2));

        public static RaylibTexture2D FromWhiteNoise(int width, int height, float factor) =>
            new RaylibTexture2D(RaylibTextureUtils.WhiteNoise(width, height, factor));

        public static RaylibTexture2D FromPerlinNoise(int width, int height, int offsetX, int offsetY, float scale) =>
            new RaylibTexture2D(RaylibTextureUtils.PerlinNoise(width, height, offsetX, offsetY, scale));

        public static RaylibTexture2D FromCellular(int width, int height, int tileSize) =>
            new RaylibTexture2D(RaylibTextureUtils.Cellular(width, height, tileSize));

        #endregion
    
        
        /// <summary>
        /// Allows the wrapper to be passed directly to Raylib API methods expecting a Texture2D.
        /// </summary>
        public static implicit operator Texture2D(RaylibTexture2D wrapper) => wrapper.Texture2DStruct;
        
        
        #region Properties

        public Texture2D Texture2DStruct { get; private set; }

        public bool IsDisposed { get; private set; }

        /// <summary>
        /// OpenGL texture id.
        /// </summary>
        public uint Id => Texture2DStruct.Id;

        /// <summary>
        /// Texture base width.
        /// </summary>
        public int Width => Texture2DStruct.Width;

        /// <summary>
        /// Texture base height.
        /// </summary>
        public int Height => Texture2DStruct.Height;

        /// <summary>
        /// Mipmap levels, 1 by default.
        /// </summary>
        public int MipmapLevels => Texture2DStruct.Mipmaps;

        /// <summary>
        /// Data format (PixelFormat type).
        /// </summary>
        public PixelFormat Format => Texture2DStruct.Format;

        /// <summary>
        /// Get width and height packed in a Vector2.
        /// </summary>
        public Vector2 Dimensions => Texture2DStruct.Dimensions;

        #endregion

        /// <summary>
        /// Safe IDisposable wrapper for Raylib_cs.Texture2D.
        /// Ensures VRAM resources are explicitly released on the main thread.
        /// </summary>
        public RaylibTexture2D(Texture2D texture)
        {
            Texture2DStruct = texture;
        }

        #region Configuration & Validation

        /// <summary>
        /// Check if the texture is valid (loaded in GPU memory).
        /// </summary>
        public bool IsValid()
        {
            return Texture2DStruct.IsValid();
        }

        /// <summary>
        /// Generate GPU mipmaps for the texture. Updates the underlying struct's mipmap count.
        /// </summary>
        public RaylibTexture2D GenMipmaps()
        {
            var texture = Texture2DStruct;
            texture.GenMipmaps();
            Texture2DStruct = texture;
            return this;
        }

        /// <summary>
        /// Set the texture scaling filter mode.
        /// </summary>
        public RaylibTexture2D SetFilter(TextureFilter filter)
        {
            Texture2DStruct.SetFilter(filter);
            return this;
        }

        /// <summary>
        /// Set the texture wrapping mode (how UV coordinates outside [0,1] are handled).
        /// </summary>
        public RaylibTexture2D SetWrap(TextureWrap wrap)
        {
            Texture2DStruct.SetWrap(wrap);
            return this;
        }

        #endregion

        #region Updating Texture Data

        /// <summary>
        /// Update a texture with new pixel data from a byte array.
        /// </summary>
        public RaylibTexture2D Update(byte[] pixels)
        {
            Texture2DStruct.Update(pixels);
            return this;
        }

        /// <summary>
        /// Update a texture with new pixel data from an unmanaged memory pointer.
        /// </summary>
        public RaylibTexture2D Update(IntPtr pixels)
        {
            Texture2DStruct.Update(pixels);
            return this;
        }

        /// <summary>
        /// Update a rectangular region of a texture with new pixel data from a byte array.
        /// </summary>
        public RaylibTexture2D Update(Rectangle rec, byte[] pixels)
        {
            Texture2DStruct.Update(rec, pixels);
            return this;
        }

        /// <summary>
        /// Update a rectangular region of a texture with new pixel data from an unmanaged memory pointer.
        /// </summary>
        public RaylibTexture2D Update(Rectangle rec, IntPtr pixels)
        {
            Texture2DStruct.Update(rec, pixels);
            return this;
        }

        #endregion

        #region 2D Drawing Functions

        public RaylibTexture2D Draw(int posX, int posY, Color tint)
        {
            Texture2DStruct.Draw(posX, posY, tint);
            return this;
        }

        public RaylibTexture2D Draw(Vector2 position, Color tint)
        {
            Texture2DStruct.Draw(position, tint);
            return this;
        }

        public RaylibTexture2D Draw(Vector2 position, float rotation, float scale, Color tint)
        {
            Texture2DStruct.Draw(position, rotation, scale, tint);
            return this;
        }

        public RaylibTexture2D Draw(Rectangle source, Vector2 position, Color tint)
        {
            Texture2DStruct.Draw(source, position, tint);
            return this;
        }

        public RaylibTexture2D Draw(Rectangle source, Rectangle dest, Vector2 origin, float rotation, Color tint)
        {
            Texture2DStruct.Draw(source, dest, origin, rotation, tint);
            return this;
        }

        public RaylibTexture2D DrawNPatch(NPatchInfo nPatchInfo, Rectangle dest, Vector2 origin, float rotation, Color tint)
        {
            Texture2DStruct.DrawNPatch(nPatchInfo, dest, origin, rotation, tint);
            return this;
        }

        #endregion

        #region 3D Billboard Drawing Functions

        public RaylibTexture2D DrawBillboard(Camera3D camera, Vector3 position, float size, Color tint)
        {
            Texture2DStruct.DrawBillboard(camera, position, size, tint);
            return this;
        }

        public RaylibTexture2D DrawBillboard(Camera3D camera, Rectangle source, Vector3 position, Vector2 size, Color tint)
        {
            Texture2DStruct.DrawBillboard(camera, source, position, size, tint);
            return this;
        }

        public RaylibTexture2D DrawBillboard(Camera3D camera, Rectangle source, Vector3 position, Vector3 up, Vector2 size, Vector2 origin, float rotation, Color tint)
        {
            Texture2DStruct.DrawBillboard(camera, source, position, up, size, origin, rotation, tint);
            return this;
        }

        #endregion

        public void Dispose()
        {
            if (IsDisposed) return;
            
            Raylib.UnloadTexture(Texture2DStruct);
            IsDisposed = true;
            
            GC.SuppressFinalize(this);
        }
    }
}