using System.Numerics;
using Raylib_cs;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

public class RaylibDeferredShadingMaterial : RaylibMaterial
{
    public const int MaxLights = 4; // As defined by NR_LIGHTS

    // --- Properties ---
    public Texture2D? GPositionTexture { get; set; }
    
    public Texture2D? GNormalTexture { get; set; }
    
    public Texture2D? GAlbedoSpecTexture { get; set; }
    
    public Vector3 ViewPosition { get; set; } = Vector3.Zero;
    
    public RaylibStandardLightData[] Lights { get; } = new RaylibStandardLightData[MaxLights];

    // --- Cached Locations ---
    private readonly int _locGPosition, _locGNormal, _locGAlbedoSpec, _locViewPosition;
    private readonly int[] _locLightEnabled = new int[MaxLights];
    private readonly int[] _locLightType = new int[MaxLights];
    private readonly int[] _locLightPosition = new int[MaxLights];
    private readonly int[] _locLightTarget = new int[MaxLights];
    private readonly int[] _locLightColor = new int[MaxLights];

    public RaylibDeferredShadingMaterial(RaylibDeferredShadingShader baseShader) : base(baseShader.Shader)
    {
        _locGPosition = Raylib.GetShaderLocation(Shader, "gPosition");
        _locGNormal = Raylib.GetShaderLocation(Shader, "gNormal");
        _locGAlbedoSpec = Raylib.GetShaderLocation(Shader, "gAlbedoSpec");
        _locViewPosition = Raylib.GetShaderLocation(Shader, "viewPosition");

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
        Vector3 viewPos = ViewPosition; Raylib.SetShaderValue(Shader, _locViewPosition, &viewPos, ShaderUniformDataType.Vec3);

        for (int i = 0; i < MaxLights; i++)
        {
            ref RaylibStandardLightData light = ref Lights[i];
            
            int enabled = light.Enabled ? 1 : 0; Raylib.SetShaderValue(Shader, _locLightEnabled[i], &enabled, ShaderUniformDataType.Int);
            int type = light.Type; Raylib.SetShaderValue(Shader, _locLightType[i], &type, ShaderUniformDataType.Int);
            Vector3 pos = light.Position; Raylib.SetShaderValue(Shader, _locLightPosition[i], &pos, ShaderUniformDataType.Vec3);
            Vector3 target = light.Target; Raylib.SetShaderValue(Shader, _locLightTarget[i], &target, ShaderUniformDataType.Vec3);
            Vector4 color = light.Color; Raylib.SetShaderValue(Shader, _locLightColor[i], &color, ShaderUniformDataType.Vec4);
        }

        if (GPositionTexture.HasValue) Raylib.SetShaderValueTexture(Shader, _locGPosition, GPositionTexture.Value);
        if (GNormalTexture.HasValue) Raylib.SetShaderValueTexture(Shader, _locGNormal, GNormalTexture.Value);
        if (GAlbedoSpecTexture.HasValue) Raylib.SetShaderValueTexture(Shader, _locGAlbedoSpec, GAlbedoSpecTexture.Value);
    }
}