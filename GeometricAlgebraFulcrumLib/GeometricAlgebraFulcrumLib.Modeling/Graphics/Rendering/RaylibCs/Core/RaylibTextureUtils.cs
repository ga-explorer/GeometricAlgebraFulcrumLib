using System.Numerics;
using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core;

/// <summary>
/// Safe C# wrapper for raylib texture and render‑target functions.
/// All methods map directly to the underlying Raylib API, using standard C# types
/// (string, bool, ref struct) instead of unsafe pointers or CBool.
/// Extension methods are provided for convenient chaining.
/// </summary>
public static class RaylibTextureUtils
{
    // ========================================================================
    // Texture Loading
    // ========================================================================

    /// <summary>
    /// Load a texture from a file. The file name is automatically converted to UTF‑8.
    /// </summary>
    /// <param name="fileName">Path to the image file.</param>
    /// <returns>The loaded texture.</returns>
    public static Texture2D LoadFromFile(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            throw new ArgumentNullException(nameof(fileName));

        byte[] bytes = Encoding.UTF8.GetBytes(fileName);
        unsafe
        {
            fixed (byte* ptr = bytes)
            {
                return Raylib.LoadTexture((sbyte*)ptr);
            }
        }
    }

    /// <summary>
    /// Load a texture from an existing <see cref="Image"/> object.
    /// </summary>
    public static Texture2D LoadFromImage(Image image, bool unloadImage = false)
    {
        var texture = Raylib.LoadTextureFromImage(image);
        if (unloadImage) Raylib.UnloadImage(image);

        return texture;
    }

    /// <summary>
    /// Load a cubemap texture from an image using the specified layout.
    /// </summary>
    public static Texture2D LoadFromCubemap(Image image, CubemapLayout layout)
    {
        return Raylib.LoadTextureCubemap(image, layout);
    }

    /// <summary>
    /// Load a render texture (framebuffer) for off‑screen rendering.
    /// </summary>
    public static RenderTexture2D LoadRenderTexture(int width, int height)
    {
        return Raylib.LoadRenderTexture(width, height);
    }

    // ========================================================================
    // Validation & Unloading
    // ========================================================================

    /// <summary>
    /// Check if a texture is valid (loaded in GPU memory).
    /// </summary>
    public static bool IsValid(this Texture2D texture)
    {
        return Raylib.IsTextureValid(texture);
    }

    /// <summary>
    /// Unload a texture from GPU memory.
    /// </summary>
    public static void Unload(this Texture2D texture)
    {
        Raylib.UnloadTexture(texture);
    }

    /// <summary>
    /// Check if a render texture is valid (loaded in GPU memory).
    /// </summary>
    public static bool IsValid(this RenderTexture2D target)
    {
        return Raylib.IsRenderTextureValid(target);
    }

    /// <summary>
    /// Unload a render texture from GPU memory.
    /// </summary>
    public static void Unload(this RenderTexture2D target)
    {
        Raylib.UnloadRenderTexture(target);
    }

    // ========================================================================
    // Load Texture From Predefined Images
    // ========================================================================

    public static Texture2D Color(int width, int height, Color color)
    {
        return LoadFromImage(
            RaylibImageUtils.Color(width, height, color), 
            true
        );
    }

    public static Texture2D GradientLinear(int width, int height, int direction, Color start, Color end)
    {
        return LoadFromImage(
            RaylibImageUtils.GradientLinear(width, height, direction, start, end), 
            true
        );
    }

    public static Texture2D GradientRadial(int width, int height, float density, Color inner, Color outer)
    {
        return LoadFromImage(
            RaylibImageUtils.GradientRadial(width, height, density, inner, outer), 
            true
        );
    }
    
    public static Texture2D GradientSquare(int width, int height, float density, Color inner, Color outer)
    {
        return LoadFromImage(
            RaylibImageUtils.GradientSquare(width, height, density, inner, outer), 
            true
        );
    }
    
    public static Texture2D Checked(int width, int height, int checksX, int checksY, Color color1, Color color2)
    {
        return LoadFromImage(
            RaylibImageUtils.Checked(width, height, checksX, checksY, color1, color2), 
            true
        );
    }
    
    public static Texture2D WhiteNoise(int width, int height, float factor)
    {
        return LoadFromImage(
            RaylibImageUtils.WhiteNoise(width, height, factor), 
            true
        );
    }
    
    public static Texture2D PerlinNoise(int width, int height, int offsetX, int offsetY, float scale)
    {
        return LoadFromImage(
            RaylibImageUtils.PerlinNoise(width, height, offsetX, offsetY, scale), 
            true
        );
    }
    
    public static Texture2D Cellular(int width, int height, int tileSize)
    {
        return LoadFromImage(
            RaylibImageUtils.Cellular(width, height, tileSize), 
            true
        );
    }
    
    // ========================================================================
    // Updating Texture Data
    // ========================================================================

    /// <summary>
    /// Initializes render texture for drawing (offscreen rendering).
    /// </summary>
    public static void BeginDrawing(this RenderTexture2D target)
    {
        Raylib.BeginTextureMode(target);
    }

    /// <summary>
    /// Ends drawing to render texture.
    /// </summary>
    public static void EndDrawing(this RenderTexture2D target)
    {
        Raylib.EndTextureMode();
    }

    /// <summary>
    /// Update a texture with new pixel data from a byte array.
    /// The array must contain the full texture data (size in bytes = width * height * bytes_per_pixel).
    /// </summary>
    /// <param name="texture">Texture to update.</param>
    /// <param name="pixels">Pixel data (byte array).</param>
    public static Texture2D Update(this Texture2D texture, byte[] pixels)
    {
        if (pixels == null)
            throw new ArgumentNullException(nameof(pixels));

        unsafe
        {
            fixed (byte* ptr = pixels)
            {
                Raylib.UpdateTexture(texture, ptr);
            }
        }

        return texture;
    }

    /// <summary>
    /// Update a texture with new pixel data from an unmanaged memory pointer.
    /// </summary>
    /// <param name="texture">Texture to update.</param>
    /// <param name="pixels">Pointer to the pixel data.</param>
    public static Texture2D Update(this Texture2D texture, IntPtr pixels)
    {
        unsafe
        {
            Raylib.UpdateTexture(texture, (void*)pixels);
        }

        return texture;
    }

    /// <summary>
    /// Update a rectangular region of a texture with new pixel data from a byte array.
    /// </summary>
    /// <param name="texture">Texture to update.</param>
    /// <param name="rec">Region to update (in pixel coordinates).</param>
    /// <param name="pixels">Pixel data for the region.</param>
    public static Texture2D Update(this Texture2D texture, Rectangle rec, byte[] pixels)
    {
        if (pixels == null)
            throw new ArgumentNullException(nameof(pixels));

        unsafe
        {
            fixed (byte* ptr = pixels)
            {
                Raylib.UpdateTextureRec(texture, rec, ptr);
            }
        }

        return texture;
    }

    /// <summary>
    /// Update a rectangular region of a texture with new pixel data from an unmanaged memory pointer.
    /// </summary>
    public static Texture2D Update(this Texture2D texture, Rectangle rec, IntPtr pixels)
    {
        unsafe
        {
            Raylib.UpdateTextureRec(texture, rec, (void*)pixels);
        }

        return texture;
    }

    // ========================================================================
    // Texture Configuration
    // ========================================================================

    /// <summary>
    /// Generate GPU mipmaps for the texture. The texture's <c>mipmaps</c> field is updated.
    /// </summary>
    /// <param name="texture">Texture reference (passed by reference to update the struct).</param>
    /// <returns>The same texture for chaining.</returns>
    public static Texture2D GenMipmaps(this ref Texture2D texture)
    {
        unsafe
        {
            fixed (Texture2D* ptr = &texture)
            {
                Raylib.GenTextureMipmaps(ptr);
            }
        }
        return texture;
    }

    /// <summary>
    /// Set the texture scaling filter mode.
    /// </summary>
    /// <param name="texture">Texture to configure.</param>
    /// <param name="filter">Filter mode.</param>
    /// <returns>The same texture for chaining.</returns>
    public static Texture2D SetFilter(this Texture2D texture, TextureFilter filter)
    {
        Raylib.SetTextureFilter(texture, filter);
        return texture;
    }

    /// <summary>
    /// Set the texture wrapping mode (how UV coordinates outside [0,1] are handled).
    /// </summary>
    /// <param name="texture">Texture to configure.</param>
    /// <param name="wrap">Wrapping mode.</param>
    /// <returns>The same texture for chaining.</returns>
    public static Texture2D SetWrap(this Texture2D texture, TextureWrap wrap)
    {
        Raylib.SetTextureWrap(texture, wrap);
        return texture;
    }
        
    // ========================================================================
    // 2D Drawing Functions (2D Texture)
    // ========================================================================

    public static Texture2D Draw(this Texture2D texture, int posX, int posY, Color tint)
    {
        Raylib.DrawTexture(texture, posX, posY, tint);
        return texture;
    }

    public static Texture2D Draw(this Texture2D texture, Vector2 position, Color tint)
    {
        Raylib.DrawTextureV(texture, position, tint);
        return texture;
    }

    public static Texture2D Draw(this Texture2D texture, Vector2 position, float rotation, float scale, Color tint)
    {
        Raylib.DrawTextureEx(texture, position, rotation, scale, tint);
        return texture;
    }

    public static Texture2D Draw(this Texture2D texture, Rectangle source, Vector2 position, Color tint)
    {
        Raylib.DrawTextureRec(texture, source, position, tint);
        return texture;
    }

    public static Texture2D Draw(this Texture2D texture, Rectangle source, Rectangle dest, Vector2 origin, float rotation, Color tint)
    {
        Raylib.DrawTexturePro(texture, source, dest, origin, rotation, tint);
        return texture;
    }

    public static Texture2D DrawNPatch(this Texture2D texture, NPatchInfo nPatchInfo, Rectangle dest, Vector2 origin, float rotation, Color tint)
    {
        Raylib.DrawTextureNPatch(texture, nPatchInfo, dest, origin, rotation, tint);
        return texture;
    }
    
    // ========================================================================
    // 3D Billboard Drawing Functions (2D Texture)
    // ========================================================================

    public static Texture2D DrawBillboard(this Texture2D texture, Camera3D camera, Vector3 position, float size, Color tint)
    {
        Raylib.DrawBillboard(camera, texture, position, size, tint);
        return texture;
    }

    public static Texture2D DrawBillboard(this Texture2D texture, Camera3D camera, Rectangle source, Vector3 position, Vector2 size, Color tint)
    {
        Raylib.DrawBillboardRec(camera, texture, source, position, size, tint);
        return texture;
    }

    public static Texture2D DrawBillboard(this Texture2D texture, Camera3D camera, Rectangle source, Vector3 position, Vector3 up, Vector2 size, Vector2 origin, float rotation, Color tint)
    {
        Raylib.DrawBillboardPro(camera, texture, source, position, up, size, origin, rotation, tint);
        return texture;
    }
}