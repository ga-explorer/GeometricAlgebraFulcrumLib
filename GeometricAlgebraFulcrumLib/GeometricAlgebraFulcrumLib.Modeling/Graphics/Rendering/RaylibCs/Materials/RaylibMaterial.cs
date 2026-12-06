using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

/// <summary>
/// Base abstract class for strongly typed, dictionary-free Raylib materials.
/// </summary>
public abstract class RaylibMaterial
{
    public static class Lighting
    {
        public static RaylibDeferredShadingMaterial DeferredShading(RaylibDeferredShadingShader shader) => new RaylibDeferredShadingMaterial(shader);
        
        public static RaylibFogMaterial Fog(RaylibFogShader shader) => new RaylibFogMaterial(shader);
        
        public static RaylibForwardLightingMaterial ForwardLighting(RaylibForwardLightingShader shader) => new RaylibForwardLightingMaterial(shader);
        
        public static RaylibNormalmapMaterial Normalmap(RaylibNormalmapShader shader) => new RaylibNormalmapMaterial(shader);
        
        public static RaylibPbrMaterial Pbr(RaylibPbrShader shader) => new RaylibPbrMaterial(shader);
        
        public static RaylibPhongMaterial Phong(RaylibPhongShader shader) => new RaylibPhongMaterial(shader);
        
        public static RaylibShadowmapMaterial Shadowmap(RaylibShadowmapShader shader) => new RaylibShadowmapMaterial(shader);
    }

    public static class Utility
    {
        public static RaylibGBufferMaterial RaylibGBuffer(RaylibGBufferShader shader) => new RaylibGBufferMaterial(shader);

    }
    
    /// <summary>
    /// The underlying native Raylib shader associated with this material.
    /// </summary>
    public Shader Shader { get; }

    /// <summary>
    /// Uploads all strongly-typed C# properties directly to the GPU shader uniforms.
    /// This should be called immediately before drawing the associated mesh.
    /// </summary>
    public abstract void ApplyUniforms();

    
    protected RaylibMaterial(Shader shader)
    {
        Shader = shader;
        
        // REQUIRED FOR INSTANCING: Map GLSL "instanceTransform" attribute to Raylib's MatrixModel location
        unsafe
        {
            int instanceLoc = Raylib.GetShaderLocationAttrib(Shader, "instanceTransform");
            if (instanceLoc != -1)
            {
                Shader.Locs[(int)ShaderLocationIndex.MatrixModel] = instanceLoc;
            }
        }
    }
}