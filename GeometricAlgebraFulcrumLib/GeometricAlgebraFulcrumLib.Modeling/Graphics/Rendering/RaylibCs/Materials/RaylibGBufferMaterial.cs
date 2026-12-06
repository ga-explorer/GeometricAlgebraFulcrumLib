using Raylib_cs;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

public class RaylibGBufferMaterial : RaylibMaterial
{
    // --- Properties ---
    public Texture2D? DiffuseTexture { get; set; }
    
    public Texture2D? SpecularTexture { get; set; }

    // --- Cached Locations ---
    private readonly int _locDiffuseTexture, _locSpecularTexture;

    public RaylibGBufferMaterial(RaylibGBufferShader baseShader) : base(baseShader.Shader)
    {
        _locDiffuseTexture = Raylib.GetShaderLocation(Shader, "diffuseTexture");
        _locSpecularTexture = Raylib.GetShaderLocation(Shader, "specularTexture");
    }

    public override void ApplyUniforms()
    {
        // No unsafe primitive arrays to push for the GBuffer, just binds textures[cite: 13]
        if (DiffuseTexture.HasValue) Raylib.SetShaderValueTexture(Shader, _locDiffuseTexture, DiffuseTexture.Value);
        if (SpecularTexture.HasValue) Raylib.SetShaderValueTexture(Shader, _locSpecularTexture, SpecularTexture.Value);
    }
}