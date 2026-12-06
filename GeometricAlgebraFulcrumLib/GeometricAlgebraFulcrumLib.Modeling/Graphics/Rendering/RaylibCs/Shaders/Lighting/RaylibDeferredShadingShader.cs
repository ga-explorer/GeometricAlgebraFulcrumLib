using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// Executes the lighting pass in a deferred rendering pipeline, calculating illumination for
/// up to 4 lights using G‑Buffer data (position, normal, albedo + specular).
/// </summary>
public sealed class RaylibDeferredShadingShader : RaylibShader
{
    public const string VertexShader = @"
#version 330 core

layout (location = 0) in vec3 vertexPosition;
layout (location = 1) in vec2 vertexTexCoord;

out vec2 texCoord;

void main()
{
    gl_Position = vec4(vertexPosition, 1.0);
    texCoord = vertexTexCoord;
}
";
    
    public const string FragmentShader = @"
#version 330 core
out vec4 finalColor;

in vec2 texCoord;
in vec2 texCoord2;

uniform sampler2D gPosition;
uniform sampler2D gNormal;
uniform sampler2D gAlbedoSpec;

struct Light {
    int enabled;
    int type;       // Unused in this demo
    vec3 position;
    vec3 target;    // Unused in this demo
    vec4 color;
};

const int NR_LIGHTS = 4;
uniform Light lights[NR_LIGHTS];
uniform vec3 viewPosition;

const float QUADRATIC = 0.032;
const float LINEAR = 0.09;

void main()
{
    vec3 fragPosition = texture(gPosition, texCoord).rgb;
    vec3 normal = texture(gNormal, texCoord).rgb;
    vec3 albedo = texture(gAlbedoSpec, texCoord).rgb;
    float specular = texture(gAlbedoSpec, texCoord).a;

    vec3 ambient = albedo*vec3(0.1f);
    vec3 viewDirection = normalize(viewPosition - fragPosition);

    for (int i = 0; i < NR_LIGHTS; i++)
    {
        if (lights[i].enabled == 0) continue;
        vec3 lightDirection = lights[i].position - fragPosition;
        vec3 diffuse = max(dot(normal, lightDirection), 0.0)*albedo*lights[i].color.xyz;

        vec3 halfwayDirection = normalize(lightDirection + viewDirection);
        float spec = pow(max(dot(normal, halfwayDirection), 0.0), 32.0);
        vec3 specular = specular*spec*lights[i].color.xyz;

        // Attenuation
        float distance = length(lights[i].position - fragPosition);
        float attenuation = 1.0/(1.0 + LINEAR*distance + QUADRATIC*distance*distance);
        diffuse *= attenuation;
        specular *= attenuation;
        ambient += diffuse + specular;
    }

    finalColor = vec4(ambient, 1.0);
}
";


    public RaylibDeferredShadingShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("gPosition");
        GetUniformLocation("gNormal");
        GetUniformLocation("gAlbedoSpec");
        GetUniformLocation("viewPosition");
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
    /// CPU‑side parameter set for the Deferred Shading shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibDeferredShadingShader shader) : base(shader) { }

        /// <summary>
        /// Binds the G‑Buffer position texture (world space positions).
        /// </summary>
        public ParameterSet SetGPositionTexture(Texture2D texture)
        {
            SetTexture("gPosition", texture);
            return this;
        }

        /// <summary>
        /// Binds the G‑Buffer normal texture (world space normals).
        /// </summary>
        public ParameterSet SetGNormalTexture(Texture2D texture)
        {
            SetTexture("gNormal", texture);
            return this;
        }

        /// <summary>
        /// Binds the G‑Buffer albedo/specular texture (RGB = albedo, A = specular power).
        /// </summary>
        public ParameterSet SetGAlbedoSpecTexture(Texture2D texture)
        {
            SetTexture("gAlbedoSpec", texture);
            return this;
        }

        /// <summary>
        /// Sets the camera/view position for specular calculations.
        /// </summary>
        public ParameterSet SetViewPosition(Vector3 viewPos)
        {
            SetValue("viewPosition", viewPos);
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