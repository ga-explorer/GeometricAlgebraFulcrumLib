using System.Numerics;
using Raylib_cs;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

public class RaylibFogMaterial : RaylibMaterial
{
    public const int MaxLights = 4; // As defined by MAX_LIGHTS

    // --- Properties ---
    public Vector4 Ambient { get; set; } = new Vector4(0.1f, 0.1f, 0.1f, 1.0f);
    
    public Vector3 ViewPos { get; set; } = Vector3.Zero;
    
    public Vector4 FogColor { get; set; } = new Vector4(0.5f, 0.5f, 0.5f, 1.0f);
    
    public float FogDensity { get; set; } = 0.015f;
    
    public RaylibStandardLightData[] Lights { get; } = new RaylibStandardLightData[MaxLights];

    // --- Cached Locations ---
    private readonly int _locAmbient, _locViewPos, _locFogColor, _locFogDensity;
    private readonly int[] _locLightEnabled = new int[MaxLights];
    private readonly int[] _locLightType = new int[MaxLights];
    private readonly int[] _locLightPosition = new int[MaxLights];
    private readonly int[] _locLightTarget = new int[MaxLights];
    private readonly int[] _locLightColor = new int[MaxLights];

    public RaylibFogMaterial(RaylibFogShader baseShader) : base(baseShader.Shader)
    {
        _locAmbient = Raylib.GetShaderLocation(Shader, "ambient");
        _locViewPos = Raylib.GetShaderLocation(Shader, "viewPos");
        _locFogColor = Raylib.GetShaderLocation(Shader, "fogColor");
        _locFogDensity = Raylib.GetShaderLocation(Shader, "fogDensity");

        for (int i = 0; i < MaxLights; i++)
        {
            _locLightEnabled[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].enabled");
            _locLightType[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].type");
            _locLightPosition[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].position");
            _locLightTarget[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].target");
            _locLightColor[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].color");
        }
    }

    public override unsafe void ApplyUniforms()
    {
        Vector4 ambient = Ambient; Raylib.SetShaderValue(Shader, _locAmbient, &ambient, ShaderUniformDataType.Vec4);
        Vector3 viewPos = ViewPos; Raylib.SetShaderValue(Shader, _locViewPos, &viewPos, ShaderUniformDataType.Vec3);
        Vector4 fogColor = FogColor; Raylib.SetShaderValue(Shader, _locFogColor, &fogColor, ShaderUniformDataType.Vec4);
        float fogDensity = FogDensity; Raylib.SetShaderValue(Shader, _locFogDensity, &fogDensity, ShaderUniformDataType.Float);

        for (int i = 0; i < MaxLights; i++)
        {
            ref RaylibStandardLightData light = ref Lights[i];
            int enabled = light.Enabled ? 1 : 0; Raylib.SetShaderValue(Shader, _locLightEnabled[i], &enabled, ShaderUniformDataType.Int);
            int type = light.Type; Raylib.SetShaderValue(Shader, _locLightType[i], &type, ShaderUniformDataType.Int);
            Vector3 pos = light.Position; Raylib.SetShaderValue(Shader, _locLightPosition[i], &pos, ShaderUniformDataType.Vec3);
            Vector3 target = light.Target; Raylib.SetShaderValue(Shader, _locLightTarget[i], &target, ShaderUniformDataType.Vec3);
            Vector4 color = light.Color; Raylib.SetShaderValue(Shader, _locLightColor[i], &color, ShaderUniformDataType.Vec4);
        }
    }
}