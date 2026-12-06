namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// A standard base rendering shader that applies basic transformation matrices and default
/// diffuse colouring.
/// </summary>
public sealed class RaylibBaseShader() : RaylibShader(VertexShader, FragmentShader)
{
    public const string VertexShader = @"
#version 330

// Input vertex attributes
in vec3 vertexPosition;
in vec2 vertexTexCoord;
in vec3 vertexNormal;
in vec4 vertexColor;

// Input uniform values
uniform mat4 mvp;

// Output vertex attributes (to fragment shader)
out vec2 fragTexCoord;
out vec4 fragColor;

// NOTE: Add your custom variables here

void main()
{
    // Send vertex attributes to fragment shader
    fragTexCoord = vertexTexCoord;
    fragColor = vertexColor;

    // Calculate final vertex position
    gl_Position = mvp*vec4(vertexPosition, 1.0);
}
";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;
in vec4 fragColor;

// Input uniform values
uniform sampler2D texture0;
uniform vec4 colDiffuse;

// Output fragment color
out vec4 finalColor;

// NOTE: Add your custom variables here

void main()
{
    // Texel color fetching from texture sampler
    vec4 texelColor = texture(texture0, fragTexCoord);

    // NOTE: Implement here your fragment shader code

    // final color is the color from the texture
    //    times the tint color (colDiffuse)
    //    times the fragment color (interpolated vertex color)
    finalColor = texelColor*colDiffuse*fragColor;
}
";

    
    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Base shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibBaseShader shader) : base(shader) { }

        // No configurable parameters.
    }
}