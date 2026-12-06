using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// The geometry pass shader for a deferred rendering pipeline. It extracts and outputs position,
/// normal, and albedo/specular data into multiple render targets.
/// </summary>
public sealed class RaylibGBufferShader : RaylibShader
{
    public const string VertexShader = @"
#version 330 core
layout (location = 0) in vec3 vertexPosition;
layout (location = 1) in vec2 vertexTexCoord;
layout (location = 2) in vec3 vertexNormal;

out vec3 fragPosition;
out vec2 fragTexCoord;
out vec3 fragNormal;

uniform mat4 matModel;
uniform mat4 matView;
uniform mat4 matProjection;

void main()
{
    vec4 worldPos = matModel*vec4(vertexPosition, 1.0);
    fragPosition = worldPos.xyz;
    fragTexCoord = vertexTexCoord;

    mat3 normalMatrix = transpose(inverse(mat3(matModel)));
    fragNormal = normalMatrix*vertexNormal;

    gl_Position = matProjection*matView*worldPos;
}
";
    
    public const string FragmentShader = @"
#version 330 core
layout (location = 0) out vec3 gPosition;
layout (location = 1) out vec3 gNormal;
layout (location = 2) out vec4 gAlbedoSpec;

in vec3 fragPosition;
in vec2 fragTexCoord;
in vec3 fragNormal;

uniform sampler2D diffuseTexture;
uniform sampler2D specularTexture;

void main()
{
    // store the fragment position vector in the first gbuffer texture
    gPosition = fragPosition;
    // also store the per-fragment normals into the gbuffer
    gNormal = normalize(fragNormal);
    // and the diffuse per-fragment color
    gAlbedoSpec.rgb = texture(diffuseTexture, fragTexCoord).rgb;
    // store specular intensity in gAlbedoSpec's alpha component
    gAlbedoSpec.a = texture(specularTexture, fragTexCoord).r;
}
";

    
    public RaylibGBufferShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("diffuseTexture");
        GetUniformLocation("specularTexture");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the G‑buffer shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibGBufferShader shader) : base(shader) { }

        /// <summary>
        /// Binds the diffuse/albedo texture.
        /// </summary>
        public ParameterSet SetDiffuseTexture(Texture2D texture)
        {
            SetTexture("diffuseTexture", texture);
            return this;
        }

        /// <summary>
        /// Binds the specular/roughness texture.
        /// </summary>
        public ParameterSet SetSpecularTexture(Texture2D texture)
        {
            SetTexture("specularTexture", texture);
            return this;
        }
    }
}