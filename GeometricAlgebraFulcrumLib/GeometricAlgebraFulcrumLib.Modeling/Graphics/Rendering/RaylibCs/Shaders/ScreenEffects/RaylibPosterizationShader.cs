namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.ScreenEffects;

/// <summary>
/// A post-processing shader that reduces the number of color tones in the image to create a
/// stylized, flat, comic-book, or retro aesthetic.
/// </summary>
public sealed class RaylibPosterizationShader() : RaylibShader(VertexShader, FragmentShader)
{
    public const string VertexShader = "";
    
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

float gamma = 0.6;
float numColors = 8.0;

void main()
{
    // Texel color fetching from texture sampler
    vec3 texelColor = texture(texture0, fragTexCoord.xy).rgb;

    texelColor = pow(texelColor, vec3(gamma, gamma, gamma));
    texelColor = texelColor*numColors;
    texelColor = floor(texelColor);
    texelColor = texelColor/numColors;
    texelColor = pow(texelColor, vec3(1.0/gamma));

    finalColor = vec4(texelColor, 1.0);
}
";

    
    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// CPU-side parameter set for the Posterization shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibPosterizationShader shader)
            : base(shader)
        {
        }

        // No parameters defined in the original shader; extend as needed.
        // Example:
        // public ParameterSet SetLevels(int levels) { SetValue("levels", levels); return this; }
    }
}