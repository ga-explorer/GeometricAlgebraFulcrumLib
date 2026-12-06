using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// The GPU Shader Resource for the PBR Pipeline. 
/// Loaded ONCE per application lifecycle.
/// </summary>
public sealed class RaylibPbrShader : RaylibShader
{
    public const string VertexShader = @"
#version 330

in mat4 instanceTransform;

in vec3 vertexPosition;
in vec2 vertexTexCoord;
in vec3 vertexNormal;
in vec4 vertexTangent;
in vec4 vertexColor;

uniform mat4 mvp;

out vec3 fragPosition;
out vec2 fragTexCoord;
out vec4 fragColor;
out vec3 fragNormal;
out mat3 TBN;

void main()
{
    vec4 instColor = vec4(instanceTransform[0].w, instanceTransform[1].w, instanceTransform[2].w, instanceTransform[3].w);
    mat4 realTransform = mat4(
        vec4(instanceTransform[0].xyz, 0.0),
        vec4(instanceTransform[1].xyz, 0.0),
        vec4(instanceTransform[2].xyz, 0.0),
        vec4(instanceTransform[3].xyz, 1.0)
    );

    mat4 mvpi = mvp * realTransform;
    mat3 normalMatrix = transpose(inverse(mat3(realTransform)));

    fragPosition = vec3(realTransform * vec4(vertexPosition, 1.0));
    fragTexCoord = vertexTexCoord * 2.0; 
    
    fragColor = vertexColor * instColor;

    vec3 vertexBinormal = cross(vertexNormal, vertexTangent.xyz) * vertexTangent.w;
    fragNormal = normalize(normalMatrix * vertexNormal);
    
    vec3 fragTangent = normalize(normalMatrix * vertexTangent.xyz);
    fragTangent = normalize(fragTangent - dot(fragTangent, fragNormal) * fragNormal);
    vec3 fragBinormal = normalize(normalMatrix * vertexBinormal);
    fragBinormal = cross(fragNormal, fragTangent);

    TBN = transpose(mat3(fragTangent, fragBinormal, fragNormal));

    gl_Position = mvpi * vec4(vertexPosition, 1.0);
}
";
    
    public const string FragmentShader = @"
#version 330

#define MAX_LIGHTS              4
#define LIGHT_DIRECTIONAL       0
#define LIGHT_POINT             1
#define PI 3.14159265358979323846

struct Light {
    int enabled;
    int type;
    vec3 position;
    vec3 target;
    vec4 color;
    float intensity;
};

// Input vertex attributes (from vertex shader)
in vec3 fragPosition;
in vec2 fragTexCoord;
in vec4 fragColor;
in vec3 fragNormal;
in vec4 shadowPos;
in mat3 TBN;

// Output fragment color
out vec4 finalColor;

// Input uniform values
uniform int numOfLights;
uniform sampler2D albedoMap;
uniform sampler2D mraMap;
uniform sampler2D normalMap;
uniform sampler2D emissiveMap; // r: Hight g:emissive

uniform vec2 tiling;
uniform vec2 offset;

uniform int useTexAlbedo;
uniform int useTexNormal;
uniform int useTexMRA;
uniform int useTexEmissive;

uniform vec4  albedoColor;
uniform vec4  emissiveColor;
uniform float normalValue;
uniform float metallicValue;
uniform float roughnessValue;
uniform float aoValue;
uniform float emissivePower;

// Input lighting values
uniform Light lights[MAX_LIGHTS];
uniform vec3 viewPos;

uniform vec3 ambientColor;
uniform float ambient;

// Reflectivity in range 0.0 to 1.0
// NOTE: Reflectivity is increased when surface view at larger angle
vec3 SchlickFresnel(float hDotV,vec3 refl)
{
    return refl + (1.0 - refl)*pow(1.0 - hDotV, 5.0);
}

float GgxDistribution(float nDotH,float roughness)
{
    float a = roughness*roughness*roughness*roughness;
    float d = nDotH*nDotH*(a - 1.0) + 1.0;
    d = PI*d*d;
    return (a/max(d,0.0000001));
}

float GeomSmith(float nDotV,float nDotL,float roughness)
{
    float r = roughness + 1.0;
    float k = r*r/8.0;
    float ik = 1.0 - k;
    float ggx1 = nDotV/(nDotV*ik + k);
    float ggx2 = nDotL/(nDotL*ik + k);
    return ggx1*ggx2;
}

vec3 ComputePBR()
{
    vec3 albedo = texture(albedoMap,vec2(fragTexCoord.x*tiling.x + offset.x, fragTexCoord.y*tiling.y + offset.y)).rgb;
    albedo = vec3(albedoColor.x*albedo.x, albedoColor.y*albedo.y, albedoColor.z*albedo.z);

    float metallic = clamp(metallicValue, 0.0, 1.0);
    float roughness = clamp(roughnessValue, 0.0, 1.0);
    float ao = clamp(aoValue, 0.0, 1.0);

    if (useTexMRA == 1)
    {
        vec4 mra = texture(mraMap, vec2(fragTexCoord.x*tiling.x + offset.x, fragTexCoord.y*tiling.y + offset.y));
        metallic = clamp(mra.r + metallicValue, 0.04, 1.0);
        roughness = clamp(mra.g + roughnessValue, 0.04, 1.0);
        ao = (mra.b + aoValue)*0.5;
    }

    vec3 N = normalize(fragNormal);
    if (useTexNormal == 1)
    {
        N = texture(normalMap, vec2(fragTexCoord.x*tiling.x + offset.x, fragTexCoord.y*tiling.y + offset.y)).rgb;
        N = normalize(N*2.0 - 1.0);
        N = normalize(N*TBN);
    }

    vec3 V = normalize(viewPos - fragPosition);

    vec3 emissive = vec3(0);
    emissive = (texture(emissiveMap, vec2(fragTexCoord.x*tiling.x + offset.x, fragTexCoord.y*tiling.y + offset.y)).rgb).g*emissiveColor.rgb*emissivePower*useTexEmissive;

    // return N;//vec3(metallic,metallic,metallic);
    // If  dia-electric use base reflectivity of 0.04 otherwise ut is a metal use albedo as base reflectivity
    vec3 baseRefl = mix(vec3(0.04), albedo.rgb, metallic);
    vec3 lightAccum = vec3(0.0);  // Acumulate lighting lum

    for (int i = 0; i < numOfLights; i++)
    {
        vec3 L = normalize(lights[i].position - fragPosition);      // Compute light vector
        vec3 H = normalize(V + L);                                  // Compute halfway bisecting vector
        float dist = length(lights[i].position - fragPosition);     // Compute distance to light
        float attenuation = 1.0/(dist*dist*0.23);                   // Compute attenuation
        vec3 radiance = lights[i].color.rgb*lights[i].intensity*attenuation; // Compute input radiance, light energy comming in

        // Cook-Torrance BRDF distribution function
        float nDotV = max(dot(N,V), 0.0000001);
        float nDotL = max(dot(N,L), 0.0000001);
        float hDotV = max(dot(H,V), 0.0);
        float nDotH = max(dot(N,H), 0.0);
        float D = GgxDistribution(nDotH, roughness);    // Larger the more micro-facets aligned to H
        float G = GeomSmith(nDotV, nDotL, roughness);   // Smaller the more micro-facets shadow
        vec3 F = SchlickFresnel(hDotV, baseRefl);       // Fresnel proportion of specular reflectance

        vec3 spec = (D*G*F)/(4.0*nDotV*nDotL);

        // Difuse and spec light can't be above 1.0
        // kD = 1.0 - kS  diffuse component is equal 1.0 - spec comonent
        vec3 kD = vec3(1.0) - F;

        // Mult kD by the inverse of metallnes, only non-metals should have diffuse light
        kD *= 1.0 - metallic;
        lightAccum += ((kD*albedo.rgb/PI + spec)*radiance*nDotL)*lights[i].enabled; // Angle of light has impact on result
    }

    vec3 ambientFinal = (ambientColor + albedo)*ambient*0.5;

    return (ambientFinal + lightAccum*ao + emissive);
}

void main()
{
    vec3 color = ComputePBR();

    // HDR tonemapping
    color = pow(color, color + vec3(1.0));

    // Gamma correction
    color = pow(color, vec3(1.0/2.2));

    finalColor = vec4(color, 1.0);
}";

    
    public RaylibPbrShader() : base(VertexShader, FragmentShader) 
    {
        // Optional: Pre-cache standard locations immediately upon loading to avoid first-frame stutters
        GetUniformLocation("numOfLights");
        GetUniformLocation("albedoMap");
        GetUniformLocation("mraMap");
        GetUniformLocation("normalMap");
        GetUniformLocation("emissiveMap");
        // ... other locations will automatically cache upon first use by a PbrMaterial
    }
    
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// The CPU-side Material Instance for the PBR Shader.
    /// Created MULTIPLE TIMES for different objects in the scene.
    /// </summary>
    public sealed class ParameterSet(RaylibPbrShader baseShader) : 
        RaylibShaderParameterSet(baseShader)
    {
        // ========================================================================
        // General Settings
        // ========================================================================

        public ParameterSet SetNumOfLights(int count)
        {
            SetValue("numOfLights", count);
            return this;
        }

        public ParameterSet SetTiling(Vector2 tiling)
        {
            SetValue("tiling", tiling);
            return this;
        }

        public ParameterSet SetOffset(Vector2 offset)
        {
            SetValue("offset", offset);
            return this;
        }

        // ========================================================================
        // Texture Maps
        // ========================================================================

        public ParameterSet SetAlbedoMap(Texture2D tex)
        {
            SetTexture("albedoMap", tex);
            return this;
        }

        public ParameterSet SetMraMap(Texture2D tex)
        {
            SetTexture("mraMap", tex);
            return this;
        }

        public ParameterSet SetNormalMap(Texture2D tex)
        {
            SetTexture("normalMap", tex);
            return this;
        }

        public ParameterSet SetEmissiveMap(Texture2D tex)
        {
            SetTexture("emissiveMap", tex);
            return this;
        }

        // ========================================================================
        // Texture Toggles
        // ========================================================================

        public ParameterSet SetUseTexAlbedo(bool use)
        {
            SetValue("useTexAlbedo", use ? 1 : 0);
            return this;
        }

        public ParameterSet SetUseTexNormal(bool use)
        {
            SetValue("useTexNormal", use ? 1 : 0);
            return this;
        }

        public ParameterSet SetUseTexMra(bool use)
        {
            SetValue("useTexMRA", use ? 1 : 0);
            return this;
        }

        public ParameterSet SetUseTexEmissive(bool use)
        {
            SetValue("useTexEmissive", use ? 1 : 0);
            return this;
        }

        // ========================================================================
        // Material Values
        // ========================================================================

        public ParameterSet SetAlbedoColor(Vector4 c)
        {
            SetValue("albedoColor", c);
            return this;
        }

        public ParameterSet SetEmissiveColor(Vector4 c)
        {
            SetValue("emissiveColor", c);
            return this;
        }

        public ParameterSet SetNormalValue(float v)
        {
            SetValue("normalValue", v);
            return this;
        }

        public ParameterSet SetMetallicValue(float v)
        {
            SetValue("metallicValue", v);
            return this;
        }

        public ParameterSet SetRoughnessValue(float v)
        {
            SetValue("roughnessValue", v);
            return this;
        }

        public ParameterSet SetAoValue(float v)
        {
            SetValue("aoValue", v);
            return this;
        }

        public ParameterSet SetEmissivePower(float v)
        {
            SetValue("emissivePower", v);
            return this;
        }

        // ========================================================================
        // Environment & Lighting
        // ========================================================================

        public ParameterSet SetViewPos(Vector3 pos)
        {
            SetValue("viewPos", pos);
            return this;
        }

        public ParameterSet SetAmbientColor(Vector3 c)
        {
            SetValue("ambientColor", c);
            return this;
        }

        public ParameterSet SetAmbient(float a)
        {
            SetValue("ambient", a);
            return this;
        }

        public ParameterSet SetLight(int idx, bool enabled, int type, Vector3 pos, Vector3 target, Vector4 col, float intensity)
        {
            if (idx < 0 || idx >= 4) return this;
            
            // Dynamically assign light parameters to their specific struct array indices
            SetValue($"lights[{idx}].enabled", enabled ? 1 : 0);
            SetValue($"lights[{idx}].type", type);
            SetValue($"lights[{idx}].position", pos);
            SetValue($"lights[{idx}].target", target);
            SetValue($"lights[{idx}].color", col);
            SetValue($"lights[{idx}].intensity", intensity);
            
            return this;
        }
    }
}