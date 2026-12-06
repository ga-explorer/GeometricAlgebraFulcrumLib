
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers
{
    /// <summary>
    /// Safe IDisposable wrapper for Raylib_cs.RenderTexture2D.
    /// Ensures both the texture and depth renderbuffer in VRAM are explicitly released.
    /// </summary>
    public record RaylibRenderTexture2D : IDisposable
    {
        #region Static Loading Methods

        /// <summary>
        /// Load a render texture (framebuffer) for off‑screen rendering.
        /// </summary>
        /// <param name="width">The width of the render texture.</param>
        /// <param name="height">The height of the render texture.</param>
        /// <returns>A new safely wrapped render texture.</returns>
        public static RaylibRenderTexture2D Load(int width, int height)
        {
            return new RaylibRenderTexture2D(RaylibTextureUtils.LoadRenderTexture(width, height));
        }

        #endregion
        
        /// <summary>
        /// Allows the wrapper to be passed directly to Raylib API methods expecting a RenderTexture2D.
        /// </summary>
        public static implicit operator RenderTexture2D(RaylibRenderTexture2D wrapper) => wrapper.RenderTexture2DStruct;
        
        
        #region Properties

        public bool IsDisposed { get; private set; }

        public RenderTexture2D RenderTexture2DStruct { get; private set; }

        /// <summary>
        /// OpenGL Framebuffer Object (FBO) id.
        /// </summary>
        public uint Id => RenderTexture2DStruct.Id;

        /// <summary>
        /// Color buffer attachment texture.
        /// </summary>
        public Texture2D Texture => RenderTexture2DStruct.Texture;

        /// <summary>
        /// Depth buffer attachment texture.
        /// </summary>
        public Texture2D Depth => RenderTexture2DStruct.Depth;


        #endregion
        
        
        /// <summary>
        /// Safe IDisposable wrapper for Raylib_cs.RenderTexture2D.
        /// Ensures both the texture and depth renderbuffer in VRAM are explicitly released.
        /// </summary>
        public RaylibRenderTexture2D(RenderTexture2D renderTexture)
        {
            RenderTexture2DStruct = renderTexture;
        }


        #region Rendering & Operations

        /// <summary>
        /// Check if the render texture is valid (loaded in GPU memory).
        /// </summary>
        public bool IsValid()
        {
            return RenderTexture2DStruct.IsValid();
        }

        /// <summary>
        /// Initializes render texture for drawing (offscreen rendering).
        /// </summary>
        public RaylibRenderTexture2D BeginDrawing()
        {
            RenderTexture2DStruct.BeginDrawing();
            return this;
        }

        /// <summary>
        /// Ends drawing to render texture.
        /// </summary>
        public RaylibRenderTexture2D EndDrawing()
        {
            RenderTexture2DStruct.EndDrawing();
            return this;
        }

        #endregion

        public void Dispose()
        {
            if (IsDisposed) return;
            
            Raylib.UnloadRenderTexture(RenderTexture2DStruct);
            IsDisposed = true;
            
            GC.SuppressFinalize(this);
        }
    }
}