using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// A 3D lighting shader that applies cel‑shading (toon shading) to geometry, quantizing light
/// attenuation into distinct, hard‑edged color bands.
/// </summary>
public sealed class RaylibCelShader : RaylibShader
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
    
    public const string FrameShader = @"
#version 330

in vec3 fragPosition;
in vec2 fragTexCoord;
in vec4 fragColor;
in vec3 fragNormal;

// Raylib standard uniforms
uniform sampler2D texture0;
uniform vec4 colDiffuse;

// View position for future specular / fresnel use.
uniform vec3 viewPos;

// Number of discrete toon bands (2 = hard binary, 10 = default, 20 = near-smooth).
uniform float numBands;

// rlights.h compatible light block.
struct Light {
    int  enabled;
    int  type; // 0 = directional, 1 = point
    vec3 position;
    vec3 target;
    vec4 color;
    float attenuation;
};
uniform Light lights[4];

out vec4 finalColor;

void main() {
    vec4 texColor = texture(texture0, fragTexCoord);
    vec3 baseColor = texColor.rgb * fragColor.rgb * colDiffuse.rgb;
    vec3 norm = normalize(fragNormal);

    float lightAccum = 0.08; // ambient floor

    for (int i = 0; i < 4; i++) {
        if (lights[i].enabled == 0) continue;

        vec3 lightDir;
        if (lights[i].type == 0) {
            // Directional: direction is from position toward target.
            lightDir = normalize(lights[i].position - lights[i].target);
        } else {
            // Point: direction from surface to light.
            lightDir = normalize(lights[i].position - fragPosition);
        }

        float NdotL = max(dot(norm, lightDir), 0.0);

        // Quantize NdotL into numBands discrete steps.
        // min() guards against NdotL == 1.0 producing an out-of-range index.
        float quantized = min(floor(NdotL * numBands), numBands - 1.0) / (numBands - 1.0);
        lightAccum += quantized * lights[i].color.r;
    }

    lightAccum = clamp(lightAccum, 0.0, 1.0);
    finalColor = vec4(baseColor * lightAccum, texColor.a * colDiffuse.a);
}
"; 

    
    public RaylibCelShader() : base(VertexShader, FrameShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("viewPos");
        GetUniformLocation("numBands");
        for (int i = 0; i < 4; i++)
        {
            GetUniformLocation($"lights[{i}].enabled");
            GetUniformLocation($"lights[{i}].type");
            GetUniformLocation($"lights[{i}].position");
            GetUniformLocation($"lights[{i}].target");
            GetUniformLocation($"lights[{i}].color");
            GetUniformLocation($"lights[{i}].attenuation");
        }
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Cel shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibCelShader shader) : base(shader) { }

        /// <summary>
        /// Sets the camera/view position for specular and attenuation calculations.
        /// </summary>
        public ParameterSet SetViewPos(Vector3 viewPos)
        {
            SetValue("viewPos", viewPos);
            return this;
        }

        /// <summary>
        /// Sets the number of discrete lighting bands (higher values give smoother gradients).
        /// </summary>
        public ParameterSet SetNumBands(float numBands)
        {
            SetValue("numBands", numBands);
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
        /// <param name="attenuation">Attenuation factor (1.0 = no falloff).</param>
        public ParameterSet SetLight(int index, bool enabled, int type, Vector3 position, Vector3 target, Vector4 color, float attenuation)
        {
            if (index < 0 || index >= 4) return this;
            SetValue($"lights[{index}].enabled", enabled ? 1 : 0);
            SetValue($"lights[{index}].type", type);
            SetValue($"lights[{index}].position", position);
            SetValue($"lights[{index}].target", target);
            SetValue($"lights[{index}].color", color);
            SetValue($"lights[{index}].attenuation", attenuation);
            return this;
        }
    }
}