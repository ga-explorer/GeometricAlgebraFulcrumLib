using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Procedural;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.ScreenEffects;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Stylized;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders;

/// <summary>
/// Manages the GPU shader resource and uniform location caching. 
/// Inherit from this to load specific shader programs.
/// </summary>
public abstract class RaylibShader(string vsShaderCode, string fsShaderCode) : 
    IDisposable
{
    /// <summary>
    /// These shaders manipulate an already rendered image or screen texture to apply visual effects.
    /// </summary>
    public static class ScreenEffects
    {
        /// <summary>
        /// Converts the screen rendering into ASCII characters.
        /// </summary>
        public static RaylibAsciiShader Ascii() => new RaylibAsciiShader();
        
        /// <summary>
        /// Applies a glowing effect by accumulating sampled surrounding pixels.
        /// </summary>
        public static RaylibBloomShader Bloom() => new RaylibBloomShader();
        
        /// <summary>
        /// Smooths the image using offset weights.
        /// </summary>
        public static RaylibBlurShader Blur() => new RaylibBlurShader();
        
        /// <summary>
        /// Adjusts the contrast, brightness, and saturation of the image.
        /// </summary>
        public static RaylibColorCorrectionShader ColorCorrection() => new RaylibColorCorrectionShader();
        
        /// <summary>
        /// Creates a VR-style lens distortion, simulating chromatic aberration.
        /// </summary>
        public static RaylibDistortionShader Distortion() => new RaylibDistortionShader();
        
        /// <summary>
        /// Creates a blurred, brightened "dreamy" look through multi-sampling.
        /// </summary>
        public static RaylibDreamVisionShader DreamVision() => new RaylibDreamVisionShader();
        
        /// <summary>
        /// Warps the texture coordinates to simulate a fisheye camera lens.
        /// </summary>
        public static RaylibFisheyeShader Fisheye() => new RaylibFisheyeShader();
        
        /// <summary>
        /// Converts the image to black and white using NTSC conversion weights.
        /// </summary>
        public static RaylibGrayscaleShader Grayscale() => new RaylibGrayscaleShader();
        
        /// <summary>
        /// Reduces the visual resolution to create a blocky, pixel-art style.
        /// </summary>
        public static RaylibPixelizerShader Pixelizer() => new RaylibPixelizerShader();
        
        /// <summary>
        /// Reduces the number of colors to create a comic-book or retro look.
        /// </summary>
        public static RaylibPosterizationShader Posterization() => new RaylibPosterizationShader();
        
        /// <summary>
        /// Simulates thermal vision mapping colors based on luminance.
        /// </summary>
        public static RaylibPredatorShader Predator() => new RaylibPredatorShader();
        
        /// <summary>
        /// Adds horizontal TV-style wave interference lines.
        /// </summary>
        public static RaylibScanlinesShader Scanlines() => new RaylibScanlinesShader();
        
        /// <summary>
        /// Performs edge detection mapping using horizontal and vertical edge calculations.
        /// </summary>
        public static RaylibSobelShader Sobel() => new RaylibSobelShader();
        
        /// <summary>
        /// Distorts the texture in a circular, swirling motion around a center point.
        /// </summary>
        public static RaylibSwirlShader Swirl() => new RaylibSwirlShader();

        /// <summary>
        /// Warps texture coordinates using sine and cosine waves to create a rippling effect.
        /// </summary>
        public static RaylibWaveShader Wave() => new RaylibWaveShader();
    }

    /// <summary>
    /// These shaders calculate how light interacts with surfaces, handling illumination, shadows,
    /// and material properties.
    /// </summary>
    public static class Lighting
    {
        /// <summary>
        /// A stylized toon shader that quantizes lighting into discrete bands.
        /// </summary>
        public static RaylibCelShader Cel() => new RaylibCelShader();
        
        /// <summary>
        /// Calculates lighting from a G-buffer (position, normal, and albedo) for multiple lights.
        /// </summary>
        public static RaylibDeferredShadingShader DeferredShading() => new RaylibDeferredShadingShader();
        
        /// <summary>
        /// Calculates standard multi-point lighting and applies exponential distance-based fog.
        /// </summary>
        public static RaylibFogShader Fog() => new RaylibFogShader();

        /// <summary>
        /// Computes standard multi-light diffuse and specular calculations.
        /// </summary>
        public static RaylibForwardLightingShader ForwardLighting() => new RaylibForwardLightingShader();
        
        /// <summary>
        /// Multiplies a base texture by a baked lightmap texture.
        /// </summary>
        public static RaylibLightmapShader Lightmap() => new RaylibLightmapShader();
        
        /// <summary>
        /// Adds depth detail by calculating lighting against a provided tangent-space normal map.
        /// </summary>
        public static RaylibNormalmapShader Normalmap() => new RaylibNormalmapShader();
        
        /// <summary>
        /// Implements Physically Based Rendering using Albedo, Metallic, Roughness, and Ambient Occlusion mapping.
        /// </summary>
        public static RaylibPbrShader Pbr() => new RaylibPbrShader();
        
        /// <summary>
        /// Implements ambient, diffuse, and specular calculations specific to the Phong reflection model.
        /// </summary>
        public static RaylibPhongShader Phong() => new RaylibPhongShader();
        
        /// <summary>
        /// Implements directional lighting along with Percentage-Closer Filtering (PCF) shadow mapping.
        /// </summary>
        public static RaylibShadowmapShader Shadowmap() => new RaylibShadowmapShader();
        
        /// <summary>
        /// Creates a multi-spotlight effect that darkens fragments outside defined radii.
        /// </summary>
        public static RaylibSpotlightShader Spotlight() => new RaylibSpotlightShader();
    }

    /// <summary>
    /// These shaders apply specific artistic or illustrated visual styles to textures or materials.
    /// </summary>
    public static class Stylized
    {
        /// <summary>
        /// Renders luminance as overlapping diagonal black lines.
        /// </summary>
        public static RaylibCrossHatchingShader CrossHatching() => new RaylibCrossHatchingShader();
        
        /// <summary>
        /// Pixelates and alters the image to look like fabric cross-stitching.
        /// </summary>
        public static RaylibCrossStitchingShader CrossStitching() => new RaylibCrossStitchingShader();
        
        /// <summary>
        /// Draws a colored border around opaque parts of a texture by sampling alpha corners.
        /// </summary>
        public static RaylibOutlineShader Outline() => new RaylibOutlineShader();
        
        /// <summary>
        /// Replaces grayscale texel values with colors from a predefined indexed palette.
        /// </summary>
        public static RaylibPaletteSwitchShader PaletteSwitch() => new RaylibPaletteSwitchShader();
    }

    /// <summary>
    /// These shaders generate visuals entirely through mathematical functions rather than standard textured meshes.
    /// </summary>
    public static class Procedural
    {
        /// <summary>
        /// Procedurally draws rotating and panning rectangular shapes.
        /// </summary>
        public static RaylibCubesPanningShader CubesPanning() => new RaylibCubesPanningShader();
        
        /// <summary>
        /// A compute-like shader that visually maps prime numbers on a grid.
        /// </summary>
        public static RaylibEratosthenesShader Eratosthenes() => new RaylibEratosthenesShader();
        
        /// <summary>
        /// Implements Conway's Game of Life cellular automata rules across a texture.
        /// </summary>
        public static RaylibGameOfLifeShader GameOfLife() => new RaylibGameOfLifeShader();
        
        /// <summary>
        /// Renders complex 3D SDF (Signed Distance Field) geometry directly in the fragment shader.
        /// </summary>
        public static RaylibHybridRaymarchShader HybridRaymarch() => new RaylibHybridRaymarchShader();

        /// <summary>
        /// Generates and renders a Julia set fractal.
        /// </summary>
        public static RaylibJuliaSetShader JuliaSet() => new RaylibJuliaSetShader();
        
        /// <summary>
        /// Generates and renders a Mandelbrot set fractal.
        /// </summary>
        public static RaylibMandelbrotSetShader MandelbrotSet() => new RaylibMandelbrotSetShader();
        
        /// <summary>
        /// Fully renders a complex SDF 3D scene (primitives, lighting, shadows, AO) mathematically.
        /// </summary>
        public static RaylibRaymarchingShader Raymarching() => new RaylibRaymarchingShader();

        /// <summary>
        /// Generates a 2D rounded rectangle with borders and drop shadows using signed distance fields.
        /// </summary>
        public static RaylibRoundedRectangleShader RoundedRectangle() => new RaylibRoundedRectangleShader();
    }

    /// <summary>
    /// These shaders perform foundational rendering tasks, debugging, or simple texture operations.
    /// </summary>
    public static class Utility
    {
        /// <summary>
        /// Fetches texture color and multiplies it by a tint and vertex color.
        /// </summary>
        public static RaylibBaseShader BaseShader() => new RaylibBaseShader();
        
        /// <summary>
        /// Smoothly blends two textures together based on a dividing line.
        /// </summary>
        public static RaylibColorMixShader ColorMix() => new RaylibColorMixShader();
        
        /// <summary>
        /// Linearizes and visualizes the depth buffer.
        /// </summary>
        public static RaylibDepthRenderShader DepthRender() => new RaylibDepthRenderShader();
        
        /// <summary>
        /// Writes texture geometry into the gl_FragDepth buffer.
        /// </summary>
        public static RaylibDepthWriteShader DepthWrite() => new RaylibDepthWriteShader();
        
        /// <summary>
        /// Stores position, normal, and albedo/specular data into multiple render targets.
        /// </summary>
        public static RaylibGBufferShader GBuffer() => new RaylibGBufferShader();
        
        /// <summary>
        /// Passes through color and writes to gl_FragDepth.
        /// </summary>
        public static RaylibHybridRasterShader HybridRaster() => new RaylibHybridRasterShader();

        /// <summary>
        /// Discards pixels based on the red channel of a secondary mask texture.
        /// </summary>
        public static RaylibMaskShader Mask() => new RaylibMaskShader();

        /// <summary>
        /// Returns a flat dark color (used for rendering expanded geometry to create an outline).
        /// </summary>
        public static RaylibOutlineHullShader OutlineHull() => new RaylibOutlineHullShader();
        
        /// <summary>
        /// Renders transparent red to debug geometry overlapping.
        /// </summary>
        public static RaylibOverdrawShader Overdraw() => new RaylibOverdrawShader();
        
        /// <summary>
        /// A procedural UI shader mixing a pulsing background with a drawn circle.
        /// </summary>
        public static RaylibReloadShader Reload() => new RaylibReloadShader();
        
        /// <summary>
        /// Multiplies the texture coordinates by a uniform tiling variable.
        /// </summary>
        public static RaylibTilingShader Tiling() => new RaylibTilingShader();

        /// <summary>
        /// Interpolates between a dark and light blue color based on vertex height.
        /// </summary>
        public static RaylibVertexDisplacementShader VertexDisplacement() => new RaylibVertexDisplacementShader();
    }
    
    
    public static implicit operator Shader(RaylibShader shaderWrapper) => shaderWrapper.Shader; 
    
    
    public Shader Shader { get; } = Raylib.LoadShaderFromMemory(vsShaderCode, fsShaderCode);

    // Cache locations to avoid native string lookups every frame
    private readonly Dictionary<string, int> _uniformLocations = new Dictionary<string, int>();

    /// <summary>
    /// Gets and caches the uniform location from the GPU.
    /// </summary>
    public int GetUniformLocation(string uniformName)
    {
        if (_uniformLocations.TryGetValue(uniformName, out int location))
            return location;

        location = Raylib.GetShaderLocation(Shader, uniformName);
        _uniformLocations[uniformName] = location;
        
        return location;
    }

    // /// <summary>
    // /// Creates a blank parameter set tied to this shader.
    // /// </summary>
    // public RaylibShaderParameterSet CreateParameterSet()
    // {
    //     return new RaylibShaderParameterSet(this);
    // }

    public virtual void Dispose()
    {
        Raylib.UnloadShader(Shader);
        GC.SuppressFinalize(this);
    }
}