using System.Numerics;
using Raylib_cs;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Materials;

/// <summary>
/// A strongly-typed data material for the Physically Based Rendering pipeline.
/// </summary>
public class RaylibPbrMaterial : RaylibMaterial
{
    /// <summary>
    /// A C# struct representing the lighting struct inside the PBR fragment shader
    /// </summary>
    public struct PbrLightData
    {
        public bool Enabled;
    
        public int Type;
    
        public Vector3 Position;
    
        public Vector3 Target;
    
        public Vector4 Color;
    
        public float Intensity;
    }

    // Shader defines MAX_LIGHTS as 4
    public const int MaxLights = 4; 

    // --- General Settings ---
    public int NumOfLights { get; set; } = 0;
    
    public Vector2 Tiling { get; set; } = Vector2.One;
    
    public Vector2 Offset { get; set; } = Vector2.Zero;

    // --- Texture Maps ---
    public Texture2D? AlbedoMap { get; set; }
    
    public Texture2D? MraMap { get; set; }
    
    public Texture2D? NormalMap { get; set; }
    
    public Texture2D? EmissiveMap { get; set; }

    // --- Texture Toggles ---
    public bool UseTexAlbedo { get; set; }
    
    public bool UseTexNormal { get; set; }
    
    public bool UseTexMra { get; set; }
    
    public bool UseTexEmissive { get; set; }

    // --- Material Values ---
    public Vector4 AlbedoColor { get; set; } = Vector4.One;
    
    public Vector4 EmissiveColor { get; set; } = Vector4.Zero;
    
    public float NormalValue { get; set; } = 1.0f;
    
    public float MetallicValue { get; set; } = 0.0f;
    
    public float RoughnessValue { get; set; } = 0.5f;
    
    public float AoValue { get; set; } = 1.0f;
    
    public float EmissivePower { get; set; } = 1.0f;

    // --- Environment & Lighting ---
    public Vector3 ViewPos { get; set; } = Vector3.Zero;
    
    public Vector3 AmbientColor { get; set; } = Vector3.One;
    
    public float Ambient { get; set; } = 0.1f;

    public PbrLightData[] Lights { get; } = new PbrLightData[MaxLights];

    // --- Cached GPU Locations ---
    private readonly int _locNumOfLights, _locTiling, _locOffset;
    private readonly int _locUseTexAlbedo, _locUseTexNormal, _locUseTexMra, _locUseTexEmissive;
    private readonly int _locAlbedoColor, _locEmissiveColor, _locNormalValue, _locMetallicValue, _locRoughnessValue, _locAoValue, _locEmissivePower;
    private readonly int _locViewPos, _locAmbientColor, _locAmbient;
    private readonly int _locAlbedoMap, _locMraMap, _locNormalMap, _locEmissiveMap;

    // Arrays to hold the locations of the shader's struct array fields
    private readonly int[] _locLightEnabled = new int[MaxLights];
    private readonly int[] _locLightType = new int[MaxLights];
    private readonly int[] _locLightPos = new int[MaxLights];
    private readonly int[] _locLightTarget = new int[MaxLights];
    private readonly int[] _locLightColor = new int[MaxLights];
    private readonly int[] _locLightIntensity = new int[MaxLights];

    public RaylibPbrMaterial(RaylibPbrShader baseShader) : base(baseShader.Shader)
    {
        _locNumOfLights = Raylib.GetShaderLocation(Shader, "numOfLights");
        _locTiling = Raylib.GetShaderLocation(Shader, "tiling");
        _locOffset = Raylib.GetShaderLocation(Shader, "offset");

        _locUseTexAlbedo = Raylib.GetShaderLocation(Shader, "useTexAlbedo");
        _locUseTexNormal = Raylib.GetShaderLocation(Shader, "useTexNormal");
        _locUseTexMra = Raylib.GetShaderLocation(Shader, "useTexMRA");
        _locUseTexEmissive = Raylib.GetShaderLocation(Shader, "useTexEmissive");

        _locAlbedoColor = Raylib.GetShaderLocation(Shader, "albedoColor");
        _locEmissiveColor = Raylib.GetShaderLocation(Shader, "emissiveColor");
        _locNormalValue = Raylib.GetShaderLocation(Shader, "normalValue");
        _locMetallicValue = Raylib.GetShaderLocation(Shader, "metallicValue");
        _locRoughnessValue = Raylib.GetShaderLocation(Shader, "roughnessValue");
        _locAoValue = Raylib.GetShaderLocation(Shader, "aoValue");
        _locEmissivePower = Raylib.GetShaderLocation(Shader, "emissivePower");

        _locViewPos = Raylib.GetShaderLocation(Shader, "viewPos");
        _locAmbientColor = Raylib.GetShaderLocation(Shader, "ambientColor");
        _locAmbient = Raylib.GetShaderLocation(Shader, "ambient");

        _locAlbedoMap = Raylib.GetShaderLocation(Shader, "albedoMap");
        _locMraMap = Raylib.GetShaderLocation(Shader, "mraMap");
        _locNormalMap = Raylib.GetShaderLocation(Shader, "normalMap");
        _locEmissiveMap = Raylib.GetShaderLocation(Shader, "emissiveMap");

        for (int i = 0; i < MaxLights; i++)
        {
            _locLightEnabled[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].enabled");
            _locLightType[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].type");
            _locLightPos[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].position");
            _locLightTarget[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].target");
            _locLightColor[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].color");
            _locLightIntensity[i] = Raylib.GetShaderLocation(Shader, $"lights[{i}].intensity");
        }
    }

    public override unsafe void ApplyUniforms()
    {
        // 1. General & Toggles
        int numOfLights = NumOfLights; Raylib.SetShaderValue(Shader, _locNumOfLights, &numOfLights, ShaderUniformDataType.Int);
        Vector2 tiling = Tiling; Raylib.SetShaderValue(Shader, _locTiling, &tiling, ShaderUniformDataType.Vec2);
        Vector2 offset = Offset; Raylib.SetShaderValue(Shader, _locOffset, &offset, ShaderUniformDataType.Vec2);

        int useAlbedo = UseTexAlbedo ? 1 : 0; Raylib.SetShaderValue(Shader, _locUseTexAlbedo, &useAlbedo, ShaderUniformDataType.Int);
        int useNormal = UseTexNormal ? 1 : 0; Raylib.SetShaderValue(Shader, _locUseTexNormal, &useNormal, ShaderUniformDataType.Int);
        int useMra = UseTexMra ? 1 : 0; Raylib.SetShaderValue(Shader, _locUseTexMra, &useMra, ShaderUniformDataType.Int);
        int useEmissive = UseTexEmissive ? 1 : 0; Raylib.SetShaderValue(Shader, _locUseTexEmissive, &useEmissive, ShaderUniformDataType.Int);

        // 2. Floats and Vectors
        Vector4 albedoCol = AlbedoColor; Raylib.SetShaderValue(Shader, _locAlbedoColor, &albedoCol, ShaderUniformDataType.Vec4);
        Vector4 emissiveCol = EmissiveColor; Raylib.SetShaderValue(Shader, _locEmissiveColor, &emissiveCol, ShaderUniformDataType.Vec4);
        
        float normVal = NormalValue; Raylib.SetShaderValue(Shader, _locNormalValue, &normVal, ShaderUniformDataType.Float);
        float metalVal = MetallicValue; Raylib.SetShaderValue(Shader, _locMetallicValue, &metalVal, ShaderUniformDataType.Float);
        float roughVal = RoughnessValue; Raylib.SetShaderValue(Shader, _locRoughnessValue, &roughVal, ShaderUniformDataType.Float);
        float aoVal = AoValue; Raylib.SetShaderValue(Shader, _locAoValue, &aoVal, ShaderUniformDataType.Float);
        float emissivePow = EmissivePower; Raylib.SetShaderValue(Shader, _locEmissivePower, &emissivePow, ShaderUniformDataType.Float);

        Vector3 viewPos = ViewPos; Raylib.SetShaderValue(Shader, _locViewPos, &viewPos, ShaderUniformDataType.Vec3);
        Vector3 ambientCol = AmbientColor; Raylib.SetShaderValue(Shader, _locAmbientColor, &ambientCol, ShaderUniformDataType.Vec3);
        float ambient = Ambient; Raylib.SetShaderValue(Shader, _locAmbient, &ambient, ShaderUniformDataType.Float);

        // 3. Light Array Unrolling
        for (int i = 0; i < MaxLights; i++)
        {
            ref PbrLightData light = ref Lights[i];
            
            int enabled = light.Enabled ? 1 : 0; 
            Raylib.SetShaderValue(Shader, _locLightEnabled[i], &enabled, ShaderUniformDataType.Int);
            
            int type = light.Type; 
            Raylib.SetShaderValue(Shader, _locLightType[i], &type, ShaderUniformDataType.Int);
            
            Vector3 pos = light.Position; 
            Raylib.SetShaderValue(Shader, _locLightPos[i], &pos, ShaderUniformDataType.Vec3);
            
            Vector3 target = light.Target; 
            Raylib.SetShaderValue(Shader, _locLightTarget[i], &target, ShaderUniformDataType.Vec3);
            
            Vector4 color = light.Color; 
            Raylib.SetShaderValue(Shader, _locLightColor[i], &color, ShaderUniformDataType.Vec4);
            
            float intensity = light.Intensity; 
            Raylib.SetShaderValue(Shader, _locLightIntensity[i], &intensity, ShaderUniformDataType.Float);
        }
        
        // 4. Custom PBR Texture Bindings 
        if (AlbedoMap.HasValue) Raylib.SetShaderValueTexture(Shader, _locAlbedoMap, AlbedoMap.Value);
        if (MraMap.HasValue) Raylib.SetShaderValueTexture(Shader, _locMraMap, MraMap.Value);
        if (NormalMap.HasValue) Raylib.SetShaderValueTexture(Shader, _locNormalMap, NormalMap.Value);
        if (EmissiveMap.HasValue) Raylib.SetShaderValueTexture(Shader, _locEmissiveMap, EmissiveMap.Value);
    }
}