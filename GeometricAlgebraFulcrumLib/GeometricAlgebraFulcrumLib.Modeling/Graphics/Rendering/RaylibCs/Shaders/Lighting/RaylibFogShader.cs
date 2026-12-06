using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// A 3D shader that blends the scene colors with a solid fog colour based on depth and distance
/// from the camera, simulating atmospheric scattering.
/// </summary>
public sealed class RaylibFogShader : RaylibShader
{
    public const string VertexShader = @"
#version 330

// Instancing attribute
in mat4 instanceTransform;

// Raylib standard attributes
in vec3 vertexPosition;
in vec2 vertexTexCoord;
in vec3 vertexNormal;
in vec4 vertexColor;

// Raylib standard uniform
uniform mat4 mvp;

out vec3 fragPosition;
out vec2 fragTexCoord;
out vec4 fragColor;
out vec3 fragNormal;

void main() {
    // 1. Efficiently extract packed instance color
    vec4 instColor = vec4(instanceTransform[0].w, instanceTransform[1].w, instanceTransform[2].w, instanceTransform[3].w);
    
    // 2. Reconstruct clean affine matrix using optimized vector construction
    mat4 realTransform = mat4(
        vec4(instanceTransform[0].xyz, 0.0),
        vec4(instanceTransform[1].xyz, 0.0),
        vec4(instanceTransform[2].xyz, 0.0),
        vec4(instanceTransform[3].xyz, 1.0)
    );

    mat4 mvpi = mvp * realTransform;
    mat3 normalMatrix = transpose(inverse(mat3(realTransform)));
    
    fragPosition = vec3(realTransform * vec4(vertexPosition, 1.0));
    fragTexCoord = vertexTexCoord;
    
    // 3. Combine base vertex color with the unique instance color
    fragColor = vertexColor * instColor;
    fragNormal = normalize(normalMatrix * vertexNormal);
    
    gl_Position = mvpi * vec4(vertexPosition, 1.0);
}
";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;
in vec4 fragColor;
in vec3 fragPosition;
in vec3 fragNormal;

// Input uniform values
uniform sampler2D texture0;
uniform vec4 colDiffuse;

// Output fragment color
out vec4 finalColor;

// NOTE: Add your custom variables here

#define     MAX_LIGHTS              4
#define     LIGHT_DIRECTIONAL       0
#define     LIGHT_POINT             1

struct MaterialProperty {
    vec3 color;
    int useSampler;
    sampler2D sampler;
};

struct Light {
    int enabled;
    int type;
    vec3 position;
    vec3 target;
    vec4 color;
};

// Input lighting values
uniform Light lights[MAX_LIGHTS];
uniform vec4 ambient;
uniform vec3 viewPos;
uniform vec4 fogColor;
uniform float fogDensity;

void main()
{
    // Texel color fetching from texture sampler
    vec4 texelColor = texture(texture0, fragTexCoord);
    vec3 lightDot = vec3(0.0);
    vec3 normal = normalize(fragNormal);
    vec3 viewD = normalize(viewPos - fragPosition);
    vec3 specular = vec3(0.0);

    // NOTE: Implement here your fragment shader code

    for (int i = 0; i < MAX_LIGHTS; i++)
    {
        if (lights[i].enabled == 1)
        {
            vec3 light = vec3(0.0);

            if (lights[i].type == LIGHT_DIRECTIONAL) light = -normalize(lights[i].target - lights[i].position);
            if (lights[i].type == LIGHT_POINT) light = normalize(lights[i].position - fragPosition);

            float NdotL = max(dot(normal, light), 0.0);
            lightDot += lights[i].color.rgb*NdotL;

            float specCo = 0.0;
            if (NdotL > 0.0) specCo = pow(max(0.0, dot(viewD, reflect(-(light), normal))), 16.0); // Shine: 16.0
            specular += specCo;
        }
    }

    finalColor = (texelColor*((colDiffuse + vec4(specular,1))*vec4(lightDot, 1.0)));
    finalColor += texelColor*(ambient/10.0);

    // Gamma correction
    finalColor = pow(finalColor, vec4(1.0/2.2));

    // Fog calculation
    float dist = length(viewPos - fragPosition);

    // Exponential fog
    float fogFactor = 1.0/exp((dist*fogDensity)*(dist*fogDensity));

    // Linear fog (less nice)
    //const float fogStart = 2.0;
    //const float fogEnd = 10.0;
    //float fogFactor = (fogEnd - dist)/(fogEnd - fogStart);

    fogFactor = clamp(fogFactor, 0.0, 1.0);

    finalColor = mix(fogColor, finalColor, fogFactor);
}
";
    
    
    public RaylibFogShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("ambient");
        GetUniformLocation("viewPos");
        GetUniformLocation("fogColor");
        GetUniformLocation("fogDensity");
        for (int i = 0; i < 4; i++)
        {
            GetUniformLocation($"lights[{i}].enabled");
            GetUniformLocation($"lights[{i}].type");
            GetUniformLocation($"lights[{i}].position");
            GetUniformLocation($"lights[{i}].target");
            GetUniformLocation($"lights[{i}].color");
        }
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Fog shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibFogShader shader) : base(shader) { }

        /// <summary>
        /// Sets the ambient light colour (RGBA) that mixes with fog.
        /// </summary>
        public ParameterSet SetAmbient(Vector4 ambient)
        {
            SetValue("ambient", ambient);
            return this;
        }

        /// <summary>
        /// Sets the camera/view position for depth calculations.
        /// </summary>
        public ParameterSet SetViewPos(Vector3 viewPos)
        {
            SetValue("viewPos", viewPos);
            return this;
        }

        /// <summary>
        /// Sets the color (RGBA) of the fog.
        /// </summary>
        public ParameterSet SetFogColor(Vector4 fogColor)
        {
            SetValue("fogColor", fogColor);
            return this;
        }

        /// <summary>
        /// Sets the fog density (higher values produce thicker fog).
        /// </summary>
        public ParameterSet SetFogDensity(float fogDensity)
        {
            SetValue("fogDensity", fogDensity);
            return this;
        }

        /// <summary>
        /// Configures one of up to four light sources in the scene.
        /// </summary>
        /// <param name="index">Light index (0–3).</param>
        /// <param name="enabled">Whether the light is active.</param>
        /// <param name="type">0 = directional, 1 = point, 2 = spot.</param>
        /// <param name="position">World position of the light.</param>
        /// <param name="target">Target direction (for spot/directional).</param>
        /// <param name="color">Light colour (RGBA).</param>
        public ParameterSet SetLight(int index, bool enabled, int type, Vector3 position, Vector3 target, Vector4 color)
        {
            if (index < 0 || index >= 4) return this;
            SetValue($"lights[{index}].enabled", enabled ? 1 : 0);
            SetValue($"lights[{index}].type", type);
            SetValue($"lights[{index}].position", position);
            SetValue($"lights[{index}].target", target);
            SetValue($"lights[{index}].color", color);
            return this;
        }
    }
}