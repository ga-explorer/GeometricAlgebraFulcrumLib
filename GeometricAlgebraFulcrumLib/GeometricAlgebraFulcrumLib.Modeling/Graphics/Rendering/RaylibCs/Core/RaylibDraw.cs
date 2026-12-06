using System.Numerics;
using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

/// <summary>
/// Safe C# wrapper for raylib drawing and rendering context functions.
/// All methods map directly to the underlying Raylib API, providing a clean,
/// type-safe interface for managing drawing modes, render targets, shaders,
/// blend modes, scissor regions, and VR stereo rendering.
/// </summary>
public static class RaylibDraw
{
    // ========================================================================
    // Core Drawing Context
    // ========================================================================

    /// <summary>
    /// Set background color (framebuffer clear color).
    /// </summary>
    public static void ClearBackground(Color color)
    {
        Raylib.ClearBackground(color);
    }

    /// <summary>
    /// Setup canvas (framebuffer) to start drawing.
    /// </summary>
    public static void Begin()
    {
        Raylib.BeginDrawing();
    }

    /// <summary>
    /// End canvas drawing and swap buffers (double buffering).
    /// </summary>
    public static void End()
    {
        Raylib.EndDrawing();
    }

    // ========================================================================
    // 2D Camera Mode
    // ========================================================================

    /// <summary>
    /// Initialize 2D mode with a custom camera.
    /// </summary>
    public static void Begin2D(ref Camera2D camera)
    {
        Raylib.BeginMode2D(camera);
    }

    /// <summary>
    /// Ends 2D mode with custom camera.
    /// </summary>
    public static void End2D()
    {
        Raylib.EndMode2D();
    }

    // ========================================================================
    // 3D Camera Mode
    // ========================================================================

    /// <summary>
    /// Initializes 3D mode with a custom camera.
    /// </summary>
    public static void Begin3D(ref Camera3D camera)
    {
        Raylib.BeginMode3D(camera);
    }

    /// <summary>
    /// Ends 3D mode and returns to default 2D orthographic mode.
    /// </summary>
    public static void End3D()
    {
        Raylib.EndMode3D();
    }

    // ========================================================================
    // Render Texture Mode
    // ========================================================================

    /// <summary>
    /// Initializes render texture for drawing (offscreen rendering).
    /// </summary>
    public static void BeginTexture(RenderTexture2D target)
    {
        Raylib.BeginTextureMode(target);
    }

    /// <summary>
    /// Ends drawing to render texture.
    /// </summary>
    public static void EndTexture()
    {
        Raylib.EndTextureMode();
    }

    // ========================================================================
    // Shader Mode
    // ========================================================================

    /// <summary>
    /// Begin custom shader drawing.
    /// </summary>
    public static void BeginShader(Shader shader)
    {
        Raylib.BeginShaderMode(shader);
    }

    /// <summary>
    /// End custom shader drawing (use default shader).
    /// </summary>
    public static void EndShader()
    {
        Raylib.EndShaderMode();
    }

    // ========================================================================
    // Blend Mode
    // ========================================================================

    /// <summary>
    /// Begin blending mode (alpha, additive, multiplied, etc.).
    /// </summary>
    public static void BeginBlend(BlendMode mode)
    {
        Raylib.BeginBlendMode(mode);
    }

    /// <summary>
    /// End blending mode (reset to default: alpha blending).
    /// </summary>
    public static void EndBlend()
    {
        Raylib.EndBlendMode();
    }

    // ========================================================================
    // Scissor Mode
    // ========================================================================

    /// <summary>
    /// Begin scissor mode (define screen area for following drawing).
    /// </summary>
    public static void BeginScissor(int x, int y, int width, int height)
    {
        Raylib.BeginScissorMode(x, y, width, height);
    }

    /// <summary>
    /// End scissor mode.
    /// </summary>
    public static void EndScissor()
    {
        Raylib.EndScissorMode();
    }

    // ========================================================================
    // VR Stereo Mode
    // ========================================================================

    /// <summary>
    /// Begin stereo rendering (requires VR simulator).
    /// </summary>
    public static void BeginVrStereo(ref VrStereoConfig config)
    {
        Raylib.BeginVrStereoMode(config);
    }

    /// <summary>
    /// End stereo rendering (requires VR simulator).
    /// </summary>
    public static void EndVrStereo()
    {
        Raylib.EndVrStereoMode();
    }

    // ========================================================================
    // VR Stereo Config Management
    // ========================================================================

    /// <summary>
    /// Load VR stereo config for VR simulator device parameters.
    /// </summary>
    public static VrStereoConfig LoadVrStereoConfig(VrDeviceInfo device)
    {
        return Raylib.LoadVrStereoConfig(device);
    }

    /// <summary>
    /// Unload VR stereo configs.
    /// </summary>
    public static void UnloadVrStereoConfig(ref VrStereoConfig config)
    {
        Raylib.UnloadVrStereoConfig(config);
    }

    /// <summary>
    /// Load VR stereo config for VR simulator device parameters.
    /// </summary>
    public static VrStereoConfig Load(this VrDeviceInfo device)
    {
        return Raylib.LoadVrStereoConfig(device);
    }

    /// <summary>
    /// Unload VR stereo configs.
    /// </summary>
    public static void Unload(this ref VrStereoConfig config)
    {
        Raylib.UnloadVrStereoConfig(config);
    }

    // ========================================================================
    // Drawing Functions
    // ========================================================================

    /// <summary>
    /// Shows current FPS.
    /// </summary>
    public static void Fps(int posX, int posY)
    {
        Raylib.DrawFPS(posX, posY);
    }

    /// <summary>
    /// Draw text using the default font.
    /// </summary>
    public static void Text(string text, int posX, int posY, int fontSize, Color color)
    {
        if (string.IsNullOrEmpty(text)) return;
        unsafe
        {
            fixed (byte* ptr = Encoding.UTF8.GetBytes(text + "\0"))
            {
                Raylib.DrawText((sbyte*)ptr, posX, posY, fontSize, color);
            }
        }
    }

    /// <summary>
    /// Draw text using a specific font and additional parameters.
    /// </summary>
    public static void Text(Font font, string text, Vector2 position, float fontSize, float spacing, Color tint)
    {
        if (string.IsNullOrEmpty(text)) return;
        unsafe
        {
            fixed (byte* ptr = Encoding.UTF8.GetBytes(text + "\0"))
            {
                Raylib.DrawTextEx(font, (sbyte*)ptr, position, fontSize, spacing, tint);
            }
        }
    }

    /// <summary>
    /// Draw text using Font and pro parameters (rotation).
    /// </summary>
    public static void Text(Font font, string text, Vector2 position, Vector2 origin, float rotation, float fontSize, float spacing, Color tint)
    {
        if (string.IsNullOrEmpty(text)) return;
        unsafe
        {
            fixed (byte* ptr = Encoding.UTF8.GetBytes(text + "\0"))
            {
                Raylib.DrawTextPro(font, (sbyte*)ptr, position, origin, rotation, fontSize, spacing, tint);
            }
        }
    }

    /// <summary>
    /// Draw one character (codepoint).
    /// </summary>
    public static void Character(Font font, int codepoint, Vector2 position, float fontSize, Color tint)
    {
        Raylib.DrawTextCodepoint(font, codepoint, position, fontSize, tint);
    }

    /// <summary>
    /// Draw multiple characters (codepoints).
    /// </summary>
    public static void Characters(Font font, int[] codepoints, Vector2 position, float fontSize, float spacing, Color tint)
    {
        if (codepoints.Length == 0) return;
            
        unsafe
        {
            fixed (int* ptr = codepoints)
            {
                Raylib.DrawTextCodepoints(font, ptr, codepoints.Length, position, fontSize, spacing, tint);
            }
        }
    }
}