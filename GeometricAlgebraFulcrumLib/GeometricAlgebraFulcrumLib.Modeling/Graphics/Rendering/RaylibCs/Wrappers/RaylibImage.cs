using System.Numerics;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Wrappers
{
    /// <summary>
    /// Safe IDisposable wrapper for Raylib_cs.Image.
    /// Ensures image pixel data in RAM is properly unloaded.
    /// </summary>
    public record RaylibImage : IDisposable
    {
        // ========================================================================
        // Static Image Generators (Factories)
        // ========================================================================

        public static RaylibImage FromColor(int width, int height, Color color) =>
            new RaylibImage(RaylibImageUtils.Color(width, height, color));

        public static RaylibImage FromGradientLinear(int width, int height, int direction, Color start, Color end) =>
            new RaylibImage(RaylibImageUtils.GradientLinear(width, height, direction, start, end));

        public static RaylibImage FromGradientRadial(int width, int height, float density, Color inner, Color outer) =>
            new RaylibImage(RaylibImageUtils.GradientRadial(width, height, density, inner, outer));

        public static RaylibImage FromGradientSquare(int width, int height, float density, Color inner, Color outer) =>
            new RaylibImage(RaylibImageUtils.GradientSquare(width, height, density, inner, outer));

        public static RaylibImage FromChecked(int width, int height, int checksX, int checksY, Color color1, Color color2) =>
            new RaylibImage(RaylibImageUtils.Checked(width, height, checksX, checksY, color1, color2));

        public static RaylibImage FromWhiteNoise(int width, int height, float factor) =>
            new RaylibImage(RaylibImageUtils.WhiteNoise(width, height, factor));

        public static RaylibImage FromPerlinNoise(int width, int height, int offsetX, int offsetY, float scale) =>
            new RaylibImage(RaylibImageUtils.PerlinNoise(width, height, offsetX, offsetY, scale));

        public static RaylibImage FromCellular(int width, int height, int tileSize) =>
            new RaylibImage(RaylibImageUtils.Cellular(width, height, tileSize));

        
        /// <summary>
        /// Allows the wrapper to be passed directly to Raylib API methods expecting an Image.
        /// </summary>
        public static implicit operator Image(RaylibImage wrapper) => wrapper.ImageStruct;
        
        
        public bool IsDisposed { get; private set; }

        public Image ImageStruct { get; private set; }
        
        
        /// <summary>
        /// Image base width
        /// </summary>
        public int Width => ImageStruct.Width;

        /// <summary>
        /// Image base height
        /// </summary>
        public int Height => ImageStruct.Height;

        /// <summary>
        /// Mipmap levels, 1 by default
        /// </summary>
        public int MipmapLevels => ImageStruct.Mipmaps;

        /// <summary>
        /// Data format (PixelFormat type)
        /// </summary>
        public PixelFormat Format => ImageStruct.Format;


        /// <summary>
        /// Safe IDisposable wrapper for Raylib_cs.Image.
        /// Ensures image pixel data in RAM is properly unloaded.
        /// </summary>
        public RaylibImage(Image image)
        {
            ImageStruct = image;
        }

        // ========================================================================
        // Image Format Conversion
        // ========================================================================

        public RaylibImage SetFormat(PixelFormat newFormat)
        {
            Image img = ImageStruct;
            img.SetFormat(newFormat);
            ImageStruct = img;
            return this;
        }

        public RaylibImage ToPot(Color fill)
        {
            Image img = ImageStruct;
            img.ToPot(fill);
            ImageStruct = img;
            return this;
        }

        public RaylibImage Crop(Rectangle crop)
        {
            Image img = ImageStruct;
            img.Crop(crop);
            ImageStruct = img;
            return this;
        }

        public RaylibImage AlphaCrop(float threshold)
        {
            Image img = ImageStruct;
            img.AlphaCrop(threshold);
            ImageStruct = img;
            return this;
        }

        public RaylibImage AlphaClear(Color color, float threshold)
        {
            Image img = ImageStruct;
            img.AlphaClear(color, threshold);
            ImageStruct = img;
            return this;
        }

        public RaylibImage AlphaMask(Image alphaMask)
        {
            Image img = ImageStruct;
            img.AlphaMask(alphaMask);
            ImageStruct = img;
            return this;
        }

        public RaylibImage AlphaPremultiply()
        {
            Image img = ImageStruct;
            img.AlphaPremultiply();
            ImageStruct = img;
            return this;
        }

        public RaylibImage BlurGaussian(int blurSize)
        {
            Image img = ImageStruct;
            img.BlurGaussian(blurSize);
            ImageStruct = img;
            return this;
        }

        public RaylibImage KernelConvolution(float[] kernel)
        {
            Image img = ImageStruct;
            img.KernelConvolution(kernel);
            ImageStruct = img;
            return this;
        }

        public RaylibImage Resize(int newWidth, int newHeight)
        {
            Image img = ImageStruct;
            img.Resize(newWidth, newHeight);
            ImageStruct = img;
            return this;
        }

        public RaylibImage ResizeNearestNeighbor(int newWidth, int newHeight)
        {
            Image img = ImageStruct;
            img.ResizeNearestNeighbor(newWidth, newHeight);
            ImageStruct = img;
            return this;
        }

        public RaylibImage ResizeCanvas(int newWidth, int newHeight, int offsetX, int offsetY, Color color)
        {
            Image img = ImageStruct;
            img.ResizeCanvas(newWidth, newHeight, offsetX, offsetY, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage Mipmaps()
        {
            Image img = ImageStruct;
            img.Mipmaps();
            ImageStruct = img;
            return this;
        }

        public RaylibImage Dither(int rBpp, int gBpp, int bBpp, int aBpp)
        {
            Image img = ImageStruct;
            img.Dither(rBpp, gBpp, bBpp, aBpp);
            ImageStruct = img;
            return this;
        }

        public RaylibImage FlipVertical()
        {
            Image img = ImageStruct;
            img.FlipVertical();
            ImageStruct = img;
            return this;
        }

        public RaylibImage FlipHorizontal()
        {
            Image img = ImageStruct;
            img.FlipHorizontal();
            ImageStruct = img;
            return this;
        }

        public RaylibImage Rotate(int degrees)
        {
            Image img = ImageStruct;
            img.Rotate(degrees);
            ImageStruct = img;
            return this;
        }

        public RaylibImage RotateCw()
        {
            Image img = ImageStruct;
            img.RotateCw();
            ImageStruct = img;
            return this;
        }

        public RaylibImage RotateCCw()
        {
            Image img = ImageStruct;
            img.RotateCCw();
            ImageStruct = img;
            return this;
        }

        // ========================================================================
        // Image Color Modifications
        // ========================================================================

        public RaylibImage ColorTint(Color color)
        {
            Image img = ImageStruct;
            img.ColorTint(color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage ColorInvert()
        {
            Image img = ImageStruct;
            img.ColorInvert();
            ImageStruct = img;
            return this;
        }

        public RaylibImage ColorGrayscale()
        {
            Image img = ImageStruct;
            img.ColorGrayscale();
            ImageStruct = img;
            return this;
        }

        public RaylibImage ColorContrast(float contrast)
        {
            Image img = ImageStruct;
            img.ColorContrast(contrast);
            ImageStruct = img;
            return this;
        }

        public RaylibImage ColorBrightness(int brightness)
        {
            Image img = ImageStruct;
            img.ColorBrightness(brightness);
            ImageStruct = img;
            return this;
        }

        public RaylibImage ColorReplace(Color color, Color replace)
        {
            Image img = ImageStruct;
            img.ColorReplace(color, replace);
            ImageStruct = img;
            return this;
        }

        // ========================================================================
        // Image Data Loading (Colors, Palette)
        // ========================================================================

        public Color[] LoadColors() => ImageStruct.LoadColors();

        public Color[] LoadPalette(int maxPaletteSize, out int colorCount) => 
            ImageStruct.LoadPalette(maxPaletteSize, out colorCount);

        // ========================================================================
        // Image Queries
        // ========================================================================

        public Rectangle GetAlphaBorder(float threshold) => ImageStruct.GetAlphaBorder(threshold);

        public Color GetColor(int x, int y) => ImageStruct.GetColor(x, y);

        // ========================================================================
        // Image Drawing (CPU)
        // ========================================================================

        public RaylibImage ClearBackground(Color color)
        {
            Image img = ImageStruct;
            img.ClearBackground(color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawPixel(int posX, int posY, Color color)
        {
            Image img = ImageStruct;
            img.DrawPixel(posX, posY, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawPixel(Vector2 position, Color color)
        {
            Image img = ImageStruct;
            img.DrawPixel(position, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawLine(int startPosX, int startPosY, int endPosX, int endPosY, Color color)
        {
            Image img = ImageStruct;
            img.DrawLine(startPosX, startPosY, endPosX, endPosY, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawLine(Vector2 start, Vector2 end, Color color)
        {
            Image img = ImageStruct;
            img.DrawLine(start, end, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawLine(Vector2 start, Vector2 end, int thick, Color color)
        {
            Image img = ImageStruct;
            img.DrawLine(start, end, thick, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawCircle(int centerX, int centerY, int radius, Color color)
        {
            Image img = ImageStruct;
            img.DrawCircle(centerX, centerY, radius, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawCircle(Vector2 center, int radius, Color color)
        {
            Image img = ImageStruct;
            img.DrawCircle(center, radius, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawCircleLines(int centerX, int centerY, int radius, Color color)
        {
            Image img = ImageStruct;
            img.DrawCircleLines(centerX, centerY, radius, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawCircleLines(Vector2 center, int radius, Color color)
        {
            Image img = ImageStruct;
            img.DrawCircleLines(center, radius, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawRectangle(int posX, int posY, int width, int height, Color color)
        {
            Image img = ImageStruct;
            img.DrawRectangle(posX, posY, width, height, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawRectangle(Vector2 position, Vector2 size, Color color)
        {
            Image img = ImageStruct;
            img.DrawRectangle(position, size, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawRectangle(Rectangle rec, Color color)
        {
            Image img = ImageStruct;
            img.DrawRectangle(rec, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawRectangleLines(Rectangle rec, int thick, Color color)
        {
            Image img = ImageStruct;
            img.DrawRectangleLines(rec, thick, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawTriangle(Vector2 v1, Vector2 v2, Vector2 v3, Color color)
        {
            Image img = ImageStruct;
            img.DrawTriangle(v1, v2, v3, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawTriangle(Vector2 v1, Vector2 v2, Vector2 v3, Color c1, Color c2, Color c3)
        {
            Image img = ImageStruct;
            img.DrawTriangle(v1, v2, v3, c1, c2, c3);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawTriangleLines(Vector2 v1, Vector2 v2, Vector2 v3, Color color)
        {
            Image img = ImageStruct;
            img.DrawTriangleLines(v1, v2, v3, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawTriangleFan(Vector2[] points, Color color)
        {
            Image img = ImageStruct;
            img.DrawTriangleFan(points, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawTriangleStrip(Vector2[] points, Color color)
        {
            Image img = ImageStruct;
            img.DrawTriangleStrip(points, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawImage(Image src, Rectangle srcRec, Rectangle dstRec, Color tint)
        {
            Image img = ImageStruct;
            img.DrawImage(src, srcRec, dstRec, tint);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawText(string text, int x, int y, int fontSize, Color color)
        {
            Image img = ImageStruct;
            img.DrawText(text, x, y, fontSize, color);
            ImageStruct = img;
            return this;
        }

        public RaylibImage DrawText(Font font, string text, Vector2 position, float fontSize, float spacing, Color tint)
        {
            Image img = ImageStruct;
            img.DrawText(font, text, position, fontSize, spacing, tint);
            ImageStruct = img;
            return this;
        }
        
        
        public void Dispose()
        {
            if (IsDisposed) return;
            
            // Unload uses the core extension method from RaylibImage
            ImageStruct.Unload();
            IsDisposed = true;
            
            GC.SuppressFinalize(this);
        }
    }
}