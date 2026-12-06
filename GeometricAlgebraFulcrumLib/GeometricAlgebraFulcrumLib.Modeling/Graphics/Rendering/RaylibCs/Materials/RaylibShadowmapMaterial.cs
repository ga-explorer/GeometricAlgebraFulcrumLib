using System.Numerics;
using Raylib_cs;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

public class RaylibShadowmapMaterial : RaylibMaterial
{
    // --- Properties ---
    public Vector3 LightDir { get; set; } = new Vector3(-1.0f, -1.0f, -1.0f);
    
    public Vector4 LightColor { get; set; } = Vector4.One;
    
    public Vector4 Ambient { get; set; } = new Vector4(0.2f, 0.2f, 0.2f, 1.0f);
    
    public Vector3 ViewPos { get; set; } = Vector3.Zero;
    
    public Matrix4x4 LightVp { get; set; } = Matrix4x4.Identity;
    
    public Texture2D? ShadowMap { get; set; }
    
    public int ShadowMapResolution { get; set; } = 1024;

    // --- Cached Locations ---
    private readonly int _locLightDir, _locLightColor, _locAmbient, _locViewPos;
    private readonly int _locLightVp, _locShadowMap, _locShadowMapResolution;

    public RaylibShadowmapMaterial(RaylibShadowmapShader baseShader) : base(baseShader.Shader)
    {
        _locLightDir = Raylib.GetShaderLocation(Shader, "lightDir");
        _locLightColor = Raylib.GetShaderLocation(Shader, "lightColor");
        _locAmbient = Raylib.GetShaderLocation(Shader, "ambient");
        _locViewPos = Raylib.GetShaderLocation(Shader, "viewPos");
        _locLightVp = Raylib.GetShaderLocation(Shader, "lightVP");
        _locShadowMap = Raylib.GetShaderLocation(Shader, "shadowMap");
        _locShadowMapResolution = Raylib.GetShaderLocation(Shader, "shadowMapResolution");
    }

    public override unsafe void ApplyUniforms()
    {
        Vector3 lightDir = LightDir; Raylib.SetShaderValue(Shader, _locLightDir, &lightDir, ShaderUniformDataType.Vec3);
        Vector4 lightCol = LightColor; Raylib.SetShaderValue(Shader, _locLightColor, &lightCol, ShaderUniformDataType.Vec4);
        Vector4 ambient = Ambient; Raylib.SetShaderValue(Shader, _locAmbient, &ambient, ShaderUniformDataType.Vec4);
        Vector3 viewPos = ViewPos; Raylib.SetShaderValue(Shader, _locViewPos, &viewPos, ShaderUniformDataType.Vec3);
        
        int shadowRes = ShadowMapResolution; Raylib.SetShaderValue(Shader, _locShadowMapResolution, &shadowRes, ShaderUniformDataType.Int);

        // Upload the Matrix mapping using the native Matrix4x4 overload[cite: 12]
        Raylib.SetShaderValueMatrix(Shader, _locLightVp, LightVp);

        if (ShadowMap.HasValue) Raylib.SetShaderValueTexture(Shader, _locShadowMap, ShadowMap.Value);
    }
}