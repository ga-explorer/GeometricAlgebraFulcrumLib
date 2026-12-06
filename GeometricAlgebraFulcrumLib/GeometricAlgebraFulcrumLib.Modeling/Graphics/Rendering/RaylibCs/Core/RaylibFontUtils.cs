using System.Numerics;
using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

public static class RaylibFontUtils
{
    // ========================================================================
    // Font Management
    // ========================================================================

    /// <summary>
    /// Unload font chars info data (RAM). This wraps UnloadFontData.
    /// </summary>
    /// <param name="chars">Array of GlyphInfo to unload.</param>
    public static void UnloadFontData(GlyphInfo[] chars)
    {
        if (chars.Length == 0) return;
            
        unsafe
        {
            fixed (GlyphInfo* ptr = chars)
            {
                Raylib.UnloadFontData(ptr, chars.Length);
            }
        }
    }

    /// <summary>
    /// Unload Font from GPU memory (VRAM).
    /// </summary>
    public static void Unload(this Font font)
    {
        Raylib.UnloadFont(font);
    }

    /// <summary>
    /// Export font as code file, returns true on success.
    /// </summary>
    public static bool ExportAsCode(this Font font, string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return false;
        byte[] bytes = Encoding.UTF8.GetBytes(fileName);
        byte[] nullTerminated = new byte[bytes.Length + 1];
        Array.Copy(bytes, nullTerminated, bytes.Length);
            
        unsafe
        {
            fixed (byte* ptr = nullTerminated)
            {
                return Raylib.ExportFontAsCode(font, (sbyte*)ptr);
            }
        }
    }

    // ========================================================================
    // Text Font Info Functions
    // ========================================================================

    /// <summary>
    /// Set vertical line spacing when drawing with line-breaks.
    /// </summary>
    public static void SetLineSpacing(int spacing)
    {
        Raylib.SetTextLineSpacing(spacing);
    }

    /// <summary>
    /// Measure string width for default font.
    /// </summary>
    public static int MeasureText(string text, int fontSize)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        unsafe
        {
            fixed (byte* ptr = Encoding.UTF8.GetBytes(text + "\0"))
            {
                return Raylib.MeasureText((sbyte*)ptr, fontSize);
            }
        }
    }

    /// <summary>
    /// Measure string size for a given Font.
    /// </summary>
    public static Vector2 MeasureText(this Font font, string text, float fontSize, float spacing)
    {
        if (string.IsNullOrEmpty(text)) return Vector2.Zero;
        unsafe
        {
            fixed (byte* ptr = Encoding.UTF8.GetBytes(text + "\0"))
            {
                return Raylib.MeasureTextEx(font, (sbyte*)ptr, fontSize, spacing);
            }
        }
    }

    /// <summary>
    /// Measure string size for a given Font from codepoints.
    /// </summary>
    public static Vector2 MeasureCharacters(this Font font, int[] codepoints, float fontSize, float spacing)
    {
        if (codepoints.Length == 0) return Vector2.Zero;
            
        unsafe
        {
            fixed (int* ptr = codepoints)
            {
                return Raylib.MeasureTextCodepoints(font, ptr, codepoints.Length, fontSize, spacing);
            }
        }
    }

    /// <summary>
    /// Get glyph index position in font for a codepoint (Unicode character), fallback to '?' if not found.
    /// </summary>
    public static int GetGlyphIndex(this Font font, int codepoint)
    {
        return Raylib.GetGlyphIndex(font, codepoint);
    }

    /// <summary>
    /// Get glyph font info data for a codepoint (Unicode character), fallback to '?' if not found.
    /// </summary>
    public static GlyphInfo GetGlyphInfo(this Font font, int codepoint)
    {
        return Raylib.GetGlyphInfo(font, codepoint);
    }

    /// <summary>
    /// Get glyph rectangle in font atlas for a codepoint (Unicode character), fallback to '?' if not found.
    /// </summary>
    public static Rectangle GetGlyphAtlasRectangle(this Font font, int codepoint)
    {
        return Raylib.GetGlyphAtlasRec(font, codepoint);
    }

    // ========================================================================
    // Drawing Functions
    // ========================================================================

    /// <summary>
    /// Draw text using a specific font and additional parameters.
    /// </summary>
    public static Font Draw(this Font font, string text, Vector2 position, float fontSize, float spacing, Color tint)
    {
        if (string.IsNullOrEmpty(text)) return font;
        
        unsafe
        {
            fixed (byte* ptr = Encoding.UTF8.GetBytes(text + "\0"))
            {
                Raylib.DrawTextEx(font, (sbyte*)ptr, position, fontSize, spacing, tint);
            }
        }
        
        return font;
    }

    /// <summary>
    /// Draw text using Font and pro parameters (rotation).
    /// </summary>
    public static Font Draw(this Font font, string text, Vector2 position, Vector2 origin, float rotation, float fontSize, float spacing, Color tint)
    {
        if (string.IsNullOrEmpty(text)) return font;
        
        unsafe
        {
            fixed (byte* ptr = Encoding.UTF8.GetBytes(text + "\0"))
            {
                Raylib.DrawTextPro(font, (sbyte*)ptr, position, origin, rotation, fontSize, spacing, tint);
            }
        }
        
        return font;
    }

    /// <summary>
    /// Draw one character (codepoint).
    /// </summary>
    public static Font DrawCharacter(this Font font, int codepoint, Vector2 position, float fontSize, Color tint)
    {
        Raylib.DrawTextCodepoint(font, codepoint, position, fontSize, tint);
        return font;
    }

    /// <summary>
    /// Draw multiple characters (codepoints).
    /// </summary>
    public static Font DrawCharacters(this Font font, int[] codepoints, Vector2 position, float fontSize, float spacing, Color tint)
    {
        if (codepoints.Length == 0) return font;
            
        unsafe
        {
            fixed (int* ptr = codepoints)
            {
                Raylib.DrawTextCodepoints(font, ptr, codepoints.Length, position, fontSize, spacing, tint);
            }
        }
            
        return font;
    }
}