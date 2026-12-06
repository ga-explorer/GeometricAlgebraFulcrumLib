using System.Numerics;
using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

/// <summary>
/// Safe C# wrapper for raylib text and font utility functions.
/// All methods map directly to the underlying Raylib API, using standard C# types
/// (string, bool, arrays) instead of unsafe pointers.
/// </summary>
public static class RaylibTextUtils
{
    // ========================================================================
    // Drawing Functions
    // ========================================================================

    /// <summary>
    /// Shows current FPS.
    /// </summary>
    public static void DrawFps(int posX, int posY)
    {
        Raylib.DrawFPS(posX, posY);
    }

    /// <summary>
    /// Draw text using the default font.
    /// </summary>
    public static void Draw(string text, int posX, int posY, int fontSize, Color color)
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
    public static void Draw(Font font, string text, Vector2 position, float fontSize, float spacing, Color tint)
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
    public static void Draw(Font font, string text, Vector2 position, Vector2 origin, float rotation, float fontSize, float spacing, Color tint)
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
    public static void DrawCharacter(Font font, int codepoint, Vector2 position, float fontSize, Color tint)
    {
        Raylib.DrawTextCodepoint(font, codepoint, position, fontSize, tint);
    }

    /// <summary>
    /// Draw multiple characters (codepoints).
    /// </summary>
    public static unsafe void DrawCharacters(Font font, int[] codepoints, Vector2 position, float fontSize, float spacing, Color tint)
    {
        if (codepoints.Length == 0) return;
        fixed (int* ptr = codepoints)
        {
            Raylib.DrawTextCodepoints(font, ptr, codepoints.Length, position, fontSize, spacing, tint);
        }
    }
}