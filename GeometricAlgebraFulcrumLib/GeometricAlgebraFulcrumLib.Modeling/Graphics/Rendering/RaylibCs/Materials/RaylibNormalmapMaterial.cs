using System.Numerics;
using Raylib_cs;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

public class RaylibNormalmapMaterial : RaylibMaterial
{
    // --- Properties ---
    public Texture2D? NormalMap { get; set; }
    
    public Vector3 ViewPos { get; set; } = Vector3.Zero;
    
    public Vector4 TintColor { get; set; } = Vector4.One;
    
    public Vector3 LightPos { get; set; } = Vector3.Zero;
    
    public bool UseNormalMap { get; set; } = true;
    
    public float SpecularExponent { get; set; } = 16.0f;

    // --- Cached Locations ---
    private readonly int _locNormalMap, _locViewPos, _locTintColor, _locLightPos, _locUseNormalMap, _locSpecularExponent;

    public RaylibNormalmapMaterial(RaylibNormalmapShader baseShader) : base(baseShader.Shader)
    {
        _locNormalMap = Raylib.GetShaderLocation(Shader, "normalMap");
        _locViewPos = Raylib.GetShaderLocation(Shader, "viewPos");
        _locTintColor = Raylib.GetShaderLocation(Shader, "tintColor");
        _locLightPos = Raylib.GetShaderLocation(Shader, "lightPos");
        _locUseNormalMap = Raylib.GetShaderLocation(Shader, "useNormalMap");
        _locSpecularExponent = Raylib.GetShaderLocation(Shader, "specularExponent");
    }

    public override unsafe void ApplyUniforms()
    {
        Vector3 viewPos = ViewPos; Raylib.SetShaderValue(Shader, _locViewPos, &viewPos, ShaderUniformDataType.Vec3);
        Vector4 tintColor = TintColor; Raylib.SetShaderValue(Shader, _locTintColor, &tintColor, ShaderUniformDataType.Vec4);
        Vector3 lightPos = LightPos; Raylib.SetShaderValue(Shader, _locLightPos, &lightPos, ShaderUniformDataType.Vec3);
        
        int useNormal = UseNormalMap ? 1 : 0; Raylib.SetShaderValue(Shader, _locUseNormalMap, &useNormal, ShaderUniformDataType.Int);
        float specExp = SpecularExponent; Raylib.SetShaderValue(Shader, _locSpecularExponent, &specExp, ShaderUniformDataType.Float);

        if (NormalMap.HasValue) Raylib.SetShaderValueTexture(Shader, _locNormalMap, NormalMap.Value);
    }
}