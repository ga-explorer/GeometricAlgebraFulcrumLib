using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

/// <summary>
/// Safe C# wrapper for raylib color/pixel functions.
/// All methods map directly to the underlying Raylib API, using standard C# types
/// (bool, Vector3, Vector4) instead of unsafe pointers or CBool.
/// Extension methods are provided for convenient chaining on Color structs.
/// </summary>
public static class RaylibColorUtils
{
    // ========================================================================
    // Extended Color Palette
    // ========================================================================

    // Whites & Off-Whites
    public static readonly Color White = new Color(255, 255, 255, 255);
    public static readonly Color RayWhite = new Color(245, 245, 245, 255);
    public static readonly Color AntiFlashWhite = new Color(242, 243, 244, 255); // #F2F3F4
    public static readonly Color FloralWhite = new Color(255, 250, 240, 255); // #FFFAF0
    public static readonly Color GhostWhite = new Color(248, 248, 255, 255); // #F8F8FF
    public static readonly Color Snow = new Color(255, 250, 250, 255); // #FFFAFA
    public static readonly Color Ivory = new Color(255, 255, 240, 255); // #FFFFF0
    public static readonly Color Cream = new Color(255, 253, 231, 255); // #FFFDE7

    // Grays
    public static readonly Color LightGray = new Color(200, 200, 200, 255);
    public static readonly Color Gray = new Color(130, 130, 130, 255);
    public static readonly Color DarkGray = new Color(80, 80, 80, 255);
    public static readonly Color Silver = new Color(192, 192, 192, 255); // #C0C0C0
    public static readonly Color DimGray = new Color(105, 105, 105, 255); // #696969
    public static readonly Color SlateGray = new Color(112, 128, 144, 255); // #708090
    public static readonly Color AshGray = new Color(178, 190, 181, 255); // #B2BEB5

    // Blacks & Dark Tones
    public static readonly Color Black = new Color(0, 0, 0, 255);
    public static readonly Color Blank = new Color(0, 0, 0, 0);

    // Reds
    public static readonly Color Red = new Color(230, 41, 55, 255);
    public static readonly Color Maroon = new Color(190, 33, 55, 255);
    public static readonly Color DarkRed = new Color(139, 0, 0, 255); // #8B0000
    public static readonly Color IndianRed = new Color(205, 92, 92, 255); // #CD5C5C
    public static readonly Color Firebrick = new Color(178, 34, 34, 255); // #B22222
    public static readonly Color Crimson = new Color(220, 20, 60, 255); // #DC143C
    public static readonly Color AlizarinCrimson = new Color(227, 38, 54, 255); // #E32636
    public static readonly Color DarkCandyAppleRed = new Color(164, 0, 0, 255); // #A40000
    public static readonly Color FerrariRed = new Color(255, 40, 0, 255); // #FF2800

    // Pinks
    public static readonly Color Pink = new Color(255, 109, 194, 255);
    public static readonly Color LightPink = new Color(255, 182, 193, 255); // #FFB6C1
    public static readonly Color HotPink = new Color(255, 105, 180, 255); // #FF69B4
    public static readonly Color DeepPink = new Color(255, 20, 147, 255); // #FF1493
    public static readonly Color BabyPink = new Color(244, 194, 194, 255); // #F4C2C2

    // Oranges
    public static readonly Color Orange = new Color(255, 161, 0, 255);
    public static readonly Color DarkOrange = new Color(255, 140, 0, 255); // #FF8C00
    public static readonly Color Coral = new Color(255, 127, 80, 255); // #FF7F50
    public static readonly Color Tomato = new Color(255, 99, 71, 255); // #FF6347
    public static readonly Color Salmon = new Color(250, 128, 114, 255); // #FA8072
    public static readonly Color BurntOrange = new Color(204, 85, 0, 255); // #CC5500
    public static readonly Color CadmiumOrange = new Color(237, 135, 45, 255); // #ED872D

    // Yellows & Golds
    public static readonly Color Yellow = new Color(253, 249, 0, 255);
    public static readonly Color Gold = new Color(255, 203, 0, 255);
    public static readonly Color Amber = new Color(255, 191, 0, 255); // #FFBF00
    public static readonly Color BananaYellow = new Color(255, 225, 53, 255); // #FFE135
    public static readonly Color CanaryYellow = new Color(255, 239, 0, 255); // #FFEF00
    public static readonly Color LemonChiffon = new Color(255, 250, 205, 255); // #FFFACD
    public static readonly Color Khaki = new Color(195, 176, 145, 255); // #C3B091

    // Greens
    public static readonly Color Green = new Color(0, 228, 48, 255);
    public static readonly Color Lime = new Color(0, 158, 47, 255);
    public static readonly Color DarkGreen = new Color(0, 117, 44, 255);
    public static readonly Color Emerald = new Color(80, 200, 120, 255); // #50C878
    public static readonly Color ForestGreen = new Color(34, 139, 34, 255); // #228B22
    public static readonly Color Olive = new Color(128, 128, 0, 255); // #808000
    public static readonly Color OliveDrab = new Color(107, 142, 35, 255); // #6B8E23
    public static readonly Color DarkOliveGreen = new Color(85, 107, 47, 255); // #556B2F
    public static readonly Color JungleGreen = new Color(41, 171, 135, 255); // #29AB87
    public static readonly Color KellyGreen = new Color(76, 187, 23, 255); // #4CBB17
    public static readonly Color AppleGreen = new Color(141, 182, 0, 255); // #8DB600
    public static readonly Color Asparagus = new Color(135, 169, 107, 255); // #87A96B

    // Cyans & Teals
    public static readonly Color Cyan = new Color(0, 255, 255, 255); // #00FFFF
    public static readonly Color Aqua = new Color(0, 255, 255, 255); // #00FFFF
    public static readonly Color Aquamarine = new Color(127, 255, 212, 255); // #7FFFD4
    public static readonly Color Teal = new Color(0, 128, 128, 255); // #008080
    public static readonly Color DarkCyan = new Color(0, 139, 139, 255); // #008B8B

    // Blues
    public static readonly Color SkyBlue = new Color(102, 191, 255, 255);
    public static readonly Color Blue = new Color(0, 121, 241, 255);
    public static readonly Color DarkBlue = new Color(0, 82, 172, 255);
    public static readonly Color LightBlue = new Color(173, 216, 230, 255); // #ADD8E6
    public static readonly Color SteelBlue = new Color(70, 130, 180, 255); // #4682B4
    public static readonly Color DodgerBlue = new Color(30, 144, 255, 255); // #1E90FF
    public static readonly Color Azure = new Color(0, 127, 255, 255); // #007FFF
    public static readonly Color Navy = new Color(0, 0, 128, 255); // #000080
    public static readonly Color MidnightBlue = new Color(25, 25, 112, 255); // #191970
    public static readonly Color CadetBlue = new Color(95, 158, 160, 255); // #5F9EA0
    public static readonly Color BabyBlue = new Color(137, 207, 240, 255); // #89CFF0

    // Purples & Violets
    public static readonly Color Purple = new Color(200, 122, 255, 255);
    public static readonly Color Violet = new Color(135, 60, 190, 255);
    public static readonly Color DarkPurple = new Color(112, 31, 126, 255);
    public static readonly Color Magenta = new Color(255, 0, 255, 255);
    public static readonly Color Amethyst = new Color(153, 102, 204, 255); // #9966CC
    public static readonly Color Lavender = new Color(181, 126, 220, 255); // #B57EDC
    public static readonly Color Orchid = new Color(218, 112, 214, 255); // #DA70D6
    public static readonly Color Plum = new Color(221, 160, 221, 255); // #DDA0DD
    public static readonly Color Thistle = new Color(216, 191, 216, 255); // #D8BFD8
    public static readonly Color Byzantium = new Color(112, 41, 99, 255); // #702963
    public static readonly Color DarkMagenta = new Color(139, 0, 139, 255); // #8B008B

    // Browns
    public static readonly Color Beige = new Color(211, 176, 131, 255);
    public static readonly Color Brown = new Color(127, 106, 79, 255);
    public static readonly Color DarkBrown = new Color(76, 63, 47, 255);
    public static readonly Color SaddleBrown = new Color(139, 69, 19, 255); // #8B4513
    public static readonly Color Sienna = new Color(160, 82, 45, 255); // #A0522D
    public static readonly Color BurlyWood = new Color(222, 184, 135, 255); // #DEB887
    public static readonly Color Chocolate = new Color(210, 105, 30, 255); // #D2691E
    public static readonly Color Peru = new Color(205, 133, 63, 255); // #CD853F
    public static readonly Color Tan = new Color(210, 180, 140, 255); // #D2B48C
    public static readonly Color Auburn = new Color(165, 42, 42, 255); // #A52A2A
    public static readonly Color BurntUmber = new Color(138, 51, 36, 255); // #8A3324

    // Warm Neutrals
    public static readonly Color Almond = new Color(239, 222, 205, 255); // #EFDECD
    public static readonly Color Bisque = new Color(255, 228, 196, 255); // #FFE4C4
    public static readonly Color AntiqueWhite = new Color(250, 235, 215, 255); // #FAEBD7
    public static readonly Color NavajoWhite = new Color(255, 222, 173, 255); // #FFDEAD
    public static readonly Color PeachPuff = new Color(255, 218, 185, 255); // #FFDAB9
    public static readonly Color Moccasin = new Color(255, 228, 181, 255); // #FFE4B5
    
    // ========================================================================
    // Comparison & Conversion
    // ========================================================================

    /// <summary>
    /// Checks if this color equals another.
    /// </summary>
    public static bool IsEqualTo(this Color color, Color other)
    {
        return Raylib.ColorIsEqual(color, other);
    }

    /// <summary>
    /// Returns the hexadecimal representation of the color as a 32‑bit integer (0xRRGGBBAA).
    /// </summary>
    public static int ToInt32(this Color color)
    {
        return Raylib.ColorToInt(color);
    }

    /// <summary>
    /// Converts the color to normalized float components [0..1] in RGBA order.
    /// </summary>
    public static Vector4 ToNormalized(this Color color)
    {
        return Raylib.ColorNormalize(color);
    }

    /// <summary>
    /// Creates a color from normalized float components [0..1] in RGBA order.
    /// </summary>
    public static Color FromNormalized(Vector4 normalized)
    {
        return Raylib.ColorFromNormalized(normalized);
    }

    /// <summary>
    /// Converts the color to HSV values: hue [0..360], saturation/value [0..1].
    /// </summary>
    public static Vector3 ToHsv(this Color color)
    {
        return Raylib.ColorToHSV(color);
    }

    /// <summary>
    /// Creates a color from HSV values: hue [0..360], saturation/value [0..1].
    /// </summary>
    public static Color FromHsv(float hue, float saturation, float value)
    {
        return Raylib.ColorFromHSV(hue, saturation, value);
    }

    /// <summary>
    /// Creates a color from a 32‑bit hexadecimal value (0xRRGGBBAA).
    /// </summary>
    public static Color FromHex(uint hexValue)
    {
        return Raylib.GetColor(hexValue);
    }

    // ========================================================================
    // Color Manipulation
    // ========================================================================

    /// <summary>
    /// Multiplies the color by a tint color (component‑wise).
    /// </summary>
    public static Color SetTint(this Color color, Color tint)
    {
        return Raylib.ColorTint(color, tint);
    }

    /// <summary>
    /// Adjusts the brightness of the color. Factor ranges from -1.0f (dark) to 1.0f (light).
    /// </summary>
    public static Color SetBrightness(this Color color, float factor)
    {
        return Raylib.ColorBrightness(color, factor);
    }

    /// <summary>
    /// Adjusts the contrast of the color. Contrast values between -1.0f and 1.0f.
    /// </summary>
    public static Color SetContrast(this Color color, float contrast)
    {
        return Raylib.ColorContrast(color, contrast);
    }

    /// <summary>
    /// Applies an alpha factor (0.0f fully transparent, 1.0f fully opaque) to the color.
    /// </summary>
    public static Color SetAlpha(this Color color, float alpha)
    {
        return Raylib.ColorAlpha(color, alpha);
    }

    /// <summary>
    /// Performs alpha blending: blends <paramref name="src"/> over <paramref name="dst"/>
    /// using a tint factor.
    /// </summary>
    public static Color SetAlphaBlend(Color dst, Color src, Color tint)
    {
        return Raylib.ColorAlphaBlend(dst, src, tint);
    }

    /// <summary>
    /// Linearly interpolates between two colors. Factor 0.0f yields the first, 1.0f the second.
    /// </summary>
    public static Color Lerp(this Color color, Color other, float factor)
    {
        return Raylib.ColorLerp(color, other, factor);
    }

    // ========================================================================
    // Pixel Data Utilities (lower‑level)
    // ========================================================================

    /// <summary>
    /// Gets the color of a pixel from an unmanaged memory pointer using the specified pixel format.
    /// </summary>
    public static Color GetPixelColor(IntPtr srcPtr, PixelFormat format)
    {
        unsafe
        {
            return Raylib.GetPixelColor((void*)srcPtr, format);
        }
    }

    /// <summary>
    /// Gets the color of a pixel from a byte array using the specified pixel format.
    /// The array must contain at least the bytes for one pixel.
    /// </summary>
    public static Color GetPixelColor(byte[] srcData, PixelFormat format)
    {
        if (srcData == null)
            throw new ArgumentNullException(nameof(srcData));
        unsafe
        {
            fixed (byte* ptr = srcData)
            {
                return Raylib.GetPixelColor(ptr, format);
            }
        }
    }

    /// <summary>
    /// Writes a color into an unmanaged memory pointer using the specified pixel format.
    /// </summary>
    public static void SetPixelColor(IntPtr dstPtr, Color color, PixelFormat format)
    {
        unsafe
        {
            Raylib.SetPixelColor((void*)dstPtr, color, format);
        }
    }

    /// <summary>
    /// Writes a color into a byte array at the given offset using the specified pixel format.
    /// The array must have enough space.
    /// </summary>
    public static void SetPixelColor(byte[] dstData, int offset, Color color, PixelFormat format)
    {
        if (dstData == null)
            throw new ArgumentNullException(nameof(dstData));
        if (offset < 0 || offset >= dstData.Length)
            throw new ArgumentOutOfRangeException(nameof(offset));

        unsafe
        {
            fixed (byte* ptr = &dstData[offset])
            {
                Raylib.SetPixelColor(ptr, color, format);
            }
        }
    }

    /// <summary>
    /// Returns the size in bytes of a pixel block of the given dimensions and format.
    /// </summary>
    public static int GetPixelDataSize(int width, int height, PixelFormat format)
    {
        return Raylib.GetPixelDataSize(width, height, format);
    }
}