using System.Numerics;
using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

public static class RaylibImageUtils
{
    /// <summary>
    /// Unload a render texture from GPU memory.
    /// </summary>
    public static void Unload(this Image target)
    {
        Raylib.UnloadImage(target);
    }

    public static Image Color(int width, int height, Color color)
    {
        return Raylib.GenImageColor(width, height, color);
    }

    public static Image GradientLinear(int width, int height, int direction, Color start, Color end)
    {
        return Raylib.GenImageGradientLinear(width, height, direction, start, end);
    }

    public static Image GradientRadial(int width, int height, float density, Color inner, Color outer)
    {
        return Raylib.GenImageGradientRadial(width, height, density, inner, outer);
    }
    
    public static Image GradientSquare(int width, int height, float density, Color inner, Color outer)
    {
        return Raylib.GenImageGradientSquare(width, height, density, inner, outer);
    }
    
    public static Image Checked(int width, int height, int checksX, int checksY, Color color1, Color color2)
    {
        return Raylib.GenImageChecked(width, height, checksX, checksY, color1, color2);
    }
    
    public static Image WhiteNoise(int width, int height, float factor)
    {
        return Raylib.GenImageWhiteNoise(width, height, factor);
    }
    
    public static Image PerlinNoise(int width, int height, int offsetX, int offsetY, float scale)
    {
        return Raylib.GenImagePerlinNoise(width, height, offsetX, offsetY, scale);
    }
    
    public static Image Cellular(int width, int height, int tileSize)
    {
        return Raylib.GenImageCellular(width, height, tileSize);
    }
    
    // ========================================================================
    // Image Format Conversion
    // ========================================================================

    public static ref Image SetFormat(this ref Image image, PixelFormat newFormat)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageFormat(ptr, newFormat); } }
        return ref image;
    }

    public static ref Image ToPot(this ref Image image, Color fill)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageToPOT(ptr, fill); } }
        return ref image;
    }

    public static ref Image Crop(this ref Image image, Rectangle crop)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageCrop(ptr, crop); } }
        return ref image;
    }

    public static ref Image AlphaCrop(this ref Image image, float threshold)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageAlphaCrop(ptr, threshold); } }
        return ref image;
    }

    public static ref Image AlphaClear(this ref Image image, Color color, float threshold)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageAlphaClear(ptr, color, threshold); } }
        return ref image;
    }

    public static ref Image AlphaMask(this ref Image image, Image alphaMask)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageAlphaMask(ptr, alphaMask); } }
        return ref image;
    }

    public static ref Image AlphaPremultiply(this ref Image image)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageAlphaPremultiply(ptr); } }
        return ref image;
    }

    public static ref Image BlurGaussian(this ref Image image, int blurSize)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageBlurGaussian(ptr, blurSize); } }
        return ref image;
    }

    public static ref Image KernelConvolution(this ref Image image, float[] kernel)
    {
        if (kernel.Length == 0) return ref image;
        
        unsafe 
        {
            fixed (Image* ptr = &image)
            fixed (float* kPtr = kernel)
            {
                Raylib.ImageKernelConvolution(ptr, kPtr, kernel.Length);
            }
        }
        return ref image;
    }

    public static ref Image Resize(this ref Image image, int newWidth, int newHeight)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageResize(ptr, newWidth, newHeight); } }
        return ref image;
    }

    public static ref Image ResizeNearestNeighbor(this ref Image image, int newWidth, int newHeight)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageResizeNN(ptr, newWidth, newHeight); } }
        return ref image;
    }

    public static ref Image ResizeCanvas(this ref Image image, int newWidth, int newHeight, int offsetX, int offsetY, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageResizeCanvas(ptr, newWidth, newHeight, offsetX, offsetY, color); } }
        return ref image;
    }

    public static ref Image Mipmaps(this ref Image image)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageMipmaps(ptr); } }
        return ref image;
    }

    public static ref Image Dither(this ref Image image, int rBpp, int gBpp, int bBpp, int aBpp)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDither(ptr, rBpp, gBpp, bBpp, aBpp); } }
        return ref image;
    }

    public static ref Image FlipVertical(this ref Image image)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageFlipVertical(ptr); } }
        return ref image;
    }

    public static ref Image FlipHorizontal(this ref Image image)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageFlipHorizontal(ptr); } }
        return ref image;
    }

    public static ref Image Rotate(this ref Image image, int degrees)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageRotate(ptr, degrees); } }
        return ref image;
    }

    public static ref Image RotateCw(this ref Image image)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageRotateCW(ptr); } }
        return ref image;
    }

    public static ref Image RotateCCw(this ref Image image)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageRotateCCW(ptr); } }
        return ref image;
    }

    // ========================================================================
    // Image Color Modifications
    // ========================================================================

    public static ref Image ColorTint(this ref Image image, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageColorTint(ptr, color); } }
        return ref image;
    }

    public static ref Image ColorInvert(this ref Image image)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageColorInvert(ptr); } }
        return ref image;
    }

    public static ref Image ColorGrayscale(this ref Image image)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageColorGrayscale(ptr); } }
        return ref image;
    }

    public static ref Image ColorContrast(this ref Image image, float contrast)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageColorContrast(ptr, contrast); } }
        return ref image;
    }

    public static ref Image ColorBrightness(this ref Image image, int brightness)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageColorBrightness(ptr, brightness); } }
        return ref image;
    }

    public static ref Image ColorReplace(this ref Image image, Color color, Color replace)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageColorReplace(ptr, color, replace); } }
        return ref image;
    }

    // ========================================================================
    // Image Data Loading (Colors, Palette)
    // ========================================================================

    /// <summary>
    /// Load color data from image as a Color array (RGBA - 32bit).
    /// The unmanaged memory is automatically freed after copying.
    /// </summary>
    public static Color[] LoadColors(this Image image)
    {
        unsafe
        {
            Color* colors = Raylib.LoadImageColors(image);
            if (colors == null) return [];

            int pixelCount = image.Width * image.Height;
            Color[] result = new Color[pixelCount];
            for (int i = 0; i < pixelCount; i++)
                result[i] = colors[i];

            Raylib.UnloadImageColors(colors);
            return result;
        }
    }

    /// <summary>
    /// Load colors palette from image as a Color array (RGBA - 32bit).
    /// The unmanaged memory is automatically freed after copying.
    /// </summary>
    /// <param name="image">Source image.</param>
    /// <param name="maxPaletteSize">Maximum number of colors to extract.</param>
    /// <param name="colorCount">Output: actual number of colors found.</param>
    /// <returns>Array of colors.</returns>
    public static Color[] LoadPalette(this Image image, int maxPaletteSize, out int colorCount)
    {
        int count = 0;
        unsafe
        {
            Color* palette = Raylib.LoadImagePalette(image, maxPaletteSize, &count);
            colorCount = count;
            if (palette == null || count == 0) return [];

            Color[] result = new Color[count];
            for (int i = 0; i < count; i++)
                result[i] = palette[i];

            Raylib.UnloadImagePalette(palette);
            return result;
        }
    }

    // ========================================================================
    // Image Queries
    // ========================================================================

    public static Rectangle GetAlphaBorder(this Image image, float threshold)
    {
        return Raylib.GetImageAlphaBorder(image, threshold);
    }

    public static Color GetColor(this Image image, int x, int y)
    {
        return Raylib.GetImageColor(image, x, y);
    }

    // ========================================================================
    // Image Drawing (CPU)
    // ========================================================================

    public static ref Image ClearBackground(this ref Image image, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageClearBackground(ptr, color); } }
        return ref image;
    }

    public static ref Image DrawPixel(this ref Image image, int posX, int posY, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawPixel(ptr, posX, posY, color); } }
        return ref image;
    }

    public static ref Image DrawPixel(this ref Image image, Vector2 position, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawPixelV(ptr, position, color); } }
        return ref image;
    }

    public static ref Image DrawLine(this ref Image image, int startPosX, int startPosY, int endPosX, int endPosY, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawLine(ptr, startPosX, startPosY, endPosX, endPosY, color); } }
        return ref image;
    }

    public static ref Image DrawLine(this ref Image image, Vector2 start, Vector2 end, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawLineV(ptr, start, end, color); } }
        return ref image;
    }

    public static ref Image DrawLine(this ref Image image, Vector2 start, Vector2 end, int thick, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawLineEx(ptr, start, end, thick, color); } }
        return ref image;
    }

    public static ref Image DrawCircle(this ref Image image, int centerX, int centerY, int radius, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawCircle(ptr, centerX, centerY, radius, color); } }
        return ref image;
    }

    public static ref Image DrawCircle(this ref Image image, Vector2 center, int radius, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawCircleV(ptr, center, radius, color); } }
        return ref image;
    }

    public static ref Image DrawCircleLines(this ref Image image, int centerX, int centerY, int radius, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawCircleLines(ptr, centerX, centerY, radius, color); } }
        return ref image;
    }

    public static ref Image DrawCircleLines(this ref Image image, Vector2 center, int radius, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawCircleLinesV(ptr, center, radius, color); } }
        return ref image;
    }

    public static ref Image DrawRectangle(this ref Image image, int posX, int posY, int width, int height, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawRectangle(ptr, posX, posY, width, height, color); } }
        return ref image;
    }

    public static ref Image DrawRectangle(this ref Image image, Vector2 position, Vector2 size, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawRectangleV(ptr, position, size, color); } }
        return ref image;
    }

    public static ref Image DrawRectangle(this ref Image image, Rectangle rec, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawRectangleRec(ptr, rec, color); } }
        return ref image;
    }

    public static ref Image DrawRectangleLines(this ref Image image, Rectangle rec, int thick, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawRectangleLines(ptr, rec, thick, color); } }
        return ref image;
    }

    public static ref Image DrawTriangle(this ref Image image, Vector2 v1, Vector2 v2, Vector2 v3, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawTriangle(ptr, v1, v2, v3, color); } }
        return ref image;
    }

    public static ref Image DrawTriangle(this ref Image image, Vector2 v1, Vector2 v2, Vector2 v3, Color c1, Color c2, Color c3)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawTriangleEx(ptr, v1, v2, v3, c1, c2, c3); } }
        return ref image;
    }

    public static ref Image DrawTriangleLines(this ref Image image, Vector2 v1, Vector2 v2, Vector2 v3, Color color)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDrawTriangleLines(ptr, v1, v2, v3, color); } }
        return ref image;
    }

    public static ref Image DrawTriangleFan(this ref Image image, Vector2[] points, Color color)
    {
        if (points.Length < 3) return ref image;
        
        unsafe 
        {
            fixed (Image* ptr = &image)
            fixed (Vector2* pPtr = points)
            {
                Raylib.ImageDrawTriangleFan(ptr, pPtr, points.Length, color);
            }
        }
        return ref image;
    }

    public static ref Image DrawTriangleStrip(this ref Image image, Vector2[] points, Color color)
    {
        if (points.Length < 3) return ref image;
        
        unsafe 
        {
            fixed (Image* ptr = &image)
            fixed (Vector2* pPtr = points)
            {
                Raylib.ImageDrawTriangleStrip(ptr, pPtr, points.Length, color);
            }
        }
        return ref image;
    }

    public static ref Image DrawImage(this ref Image image, Image src, Rectangle srcRec, Rectangle dstRec, Color tint)
    {
        unsafe { fixed (Image* ptr = &image) { Raylib.ImageDraw(ptr, src, srcRec, dstRec, tint); } }
        return ref image;
    }

    public static ref Image DrawText(this ref Image image, string text, int x, int y, int fontSize, Color color)
    {
        if (string.IsNullOrEmpty(text)) return ref image;
        
        unsafe
        {
            fixed (Image* ptr = &image)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
                fixed (byte* bPtr = bytes)
                {
                    Raylib.ImageDrawText(ptr, (sbyte*)bPtr, x, y, fontSize, color);
                }
            }
        }
        return ref image;
    }

    public static ref Image DrawText(this ref Image image, Font font, string text, Vector2 position, float fontSize, float spacing, Color tint)
    {
        if (string.IsNullOrEmpty(text)) return ref image;
        
        unsafe 
        {
            fixed (Image* ptr = &image)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text + "\0");
                fixed (byte* bPtr = bytes)
                {
                    Raylib.ImageDrawTextEx(ptr, font, (sbyte*)bPtr, position, fontSize, spacing, tint);
                }
            }
        }
        return ref image;
    }

}