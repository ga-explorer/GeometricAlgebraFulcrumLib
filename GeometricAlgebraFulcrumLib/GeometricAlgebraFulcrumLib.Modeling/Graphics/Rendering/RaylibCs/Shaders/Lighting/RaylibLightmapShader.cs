using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// A 3D shader that multiplies the main diffuse texture by a secondary pre‑baked lightmap texture
/// to simulate static global illumination.
/// </summary>
public sealed class RaylibLightmapShader : RaylibShader
{
    public const string VertexShader = @"
#version 330

in mat4 instanceTransform;

in vec3 vertexPosition;
in vec2 vertexTexCoord;
in vec2 vertexTexCoord2; // Secondary UVs for the lightmap
in vec4 vertexColor;

uniform mat4 mvp;

out vec2 fragTexCoord;
out vec2 fragTexCoord2;
out vec3 fragPosition;
out vec4 fragColor;

void main() {
    vec4 instColor = vec4(instanceTransform[0].w, instanceTransform[1].w, instanceTransform[2].w, instanceTransform[3].w);
    mat4 realTransform = mat4(
        vec4(instanceTransform[0].xyz, 0.0),
        vec4(instanceTransform[1].xyz, 0.0),
        vec4(instanceTransform[2].xyz, 0.0),
        vec4(instanceTransform[3].xyz, 1.0)
    );

    fragPosition = vec3(realTransform * vec4(vertexPosition, 1.0));
    fragTexCoord = vertexTexCoord;
    fragTexCoord2 = vertexTexCoord2;
    fragColor = vertexColor * instColor;
    
    gl_Position = mvp * realTransform * vec4(vertexPosition, 1.0);
}
";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;
in vec2 fragTexCoord2;
in vec3 fragPosition;
in vec4 fragColor;

// Input uniform values
uniform sampler2D texture0;
uniform sampler2D texture1;

// Output fragment color
out vec4 finalColor;

void main()
{
    // Texel color fetching from texture sampler
    vec4 texelColor = texture(texture0, fragTexCoord);
    vec4 texelColor2 = texture(texture1, fragTexCoord2);

    finalColor = texelColor*texelColor2;
}
";

    
    public RaylibLightmapShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform location
        GetUniformLocation("texture1");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Lightmap shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibLightmapShader shader) : base(shader) { }

        /// <summary>
        /// Binds the lightmap texture to be multiplied with the main colour.
        /// </summary>
        public ParameterSet SetTexture1(Texture2D texture)
        {
            SetTexture("texture1", texture);
            return this;
        }
    }
}