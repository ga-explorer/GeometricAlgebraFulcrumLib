using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs
{
    /// <summary>
    /// Safe, zero-allocation disposable scopes for Raylib drawing contexts
    /// Allows developers to use 'using' statements to guarantee End* calls are executed.
    /// </summary>
    public static class RaylibScopes
    {
        // ========================================================================
        // Factory Methods
        // ========================================================================

        /// <summary>
        /// Starts the drawing context.
        /// </summary>
        public static DrawingScope BeginDrawing() => new DrawingScope();

        /// <summary>
        /// Starts 2D camera mode.
        /// </summary>
        public static Camera2DScope BeginMode2D(ref Camera2D camera) => new Camera2DScope(ref camera);

        /// <summary>
        /// Starts 3D camera mode.
        /// </summary>
        public static Camera3DScope BeginMode3D(ref Camera3D camera) => new Camera3DScope(ref camera);

        /// <summary>
        /// Starts texture rendering mode.
        /// </summary>
        public static TextureScope BeginTextureMode(RenderTexture2D target) => new TextureScope(target);

        /// <summary>
        /// Starts shader rendering mode.
        /// </summary>
        public static ShaderScope BeginShaderMode(Shader shader) => new ShaderScope(shader);

        /// <summary>
        /// Starts custom blend mode.
        /// </summary>
        public static BlendScope BeginBlendMode(BlendMode mode) => new BlendScope(mode);

        /// <summary>
        /// Starts scissor clipping mode.
        /// </summary>
        public static ScissorScope BeginScissorMode(int x, int y, int width, int height) => new ScissorScope(x, y, width, height);

        /// <summary>
        /// Starts VR stereo rendering mode.
        /// </summary>
        public static VrStereoScope BeginVrStereoMode(ref VrStereoConfig config) => new VrStereoScope(ref config);

        // ========================================================================
        // Disposable Structs
        // ========================================================================

        public readonly struct DrawingScope : IDisposable
        {
            public DrawingScope() => RaylibDraw.Begin();
            public void Dispose() => RaylibDraw.End();   //
        }

        public readonly ref struct Camera2DScope
        {
            public Camera2DScope(ref Camera2D camera) => RaylibDraw.Begin2D(ref camera);
            public void Dispose() => RaylibDraw.End2D();
        }

        public readonly ref struct Camera3DScope
        {
            public Camera3DScope(ref Camera3D camera) => RaylibDraw.Begin3D(ref camera);
            public void Dispose() => RaylibDraw.End3D();
        }

        public readonly struct TextureScope : IDisposable
        {
            public TextureScope(RenderTexture2D target) => RaylibDraw.BeginTexture(target);
            public void Dispose() => RaylibDraw.EndTexture();
        }

        public readonly struct ShaderScope : IDisposable
        {
            public ShaderScope(Shader shader) => RaylibDraw.BeginShader(shader);
            public void Dispose() => RaylibDraw.EndShader();
        }

        public readonly struct BlendScope : IDisposable
        {
            public BlendScope(BlendMode mode) => RaylibDraw.BeginBlend(mode);
            public void Dispose() => RaylibDraw.EndBlend();
        }

        public readonly struct ScissorScope : IDisposable
        {
            public ScissorScope(int x, int y, int width, int height) => RaylibDraw.BeginScissor(x, y, width, height);
            public void Dispose() => RaylibDraw.EndScissor();
        }

        public readonly ref struct VrStereoScope
        {
            public VrStereoScope(ref VrStereoConfig config) => RaylibDraw.BeginVrStereo(ref config);
            public void Dispose() => RaylibDraw.EndVrStereo();
        }
    }
}