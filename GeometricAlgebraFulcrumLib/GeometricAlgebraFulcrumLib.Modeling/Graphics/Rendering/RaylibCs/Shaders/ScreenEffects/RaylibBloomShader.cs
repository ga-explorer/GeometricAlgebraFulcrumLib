namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.ScreenEffects;

/// <summary>
/// A post-processing shader that applies a bloom effect to simulate light bleeding from
/// bright areas of the image.
/// </summary>
public sealed class RaylibBloomShader() : RaylibShader(VertexShader, FragmentShader)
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

const vec2 size = vec2(800, 450);   // Framebuffer size
const float samples = 5.0;          // Pixels per axis; higher = bigger glow, worse performance
const float quality = 2.5;          // Defines size factor: Lower = smaller glow, better quality

void main()
{
    vec4 sum = vec4(0);
    vec2 sizeFactor = vec2(1)/size*quality;

    // Texel color fetching from texture sampler
    vec4 source = texture(texture0, fragTexCoord);

    const int range = 2;            // should be = (samples - 1)/2;

    for (int x = -range; x <= range; x++)
    {
        for (int y = -range; y <= range; y++)
        {
            sum += texture(texture0, fragTexCoord + vec2(x, y)*sizeFactor);
        }
    }

    // Calculate final fragment color
    finalColor = ((sum/(samples*samples)) + source)*colDiffuse;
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
    /// CPU-side parameter set for the Bloom shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibBloomShader shader)
            : base(shader)
        {
        }

        // No parameters defined in the original shader; extend as needed.
        // Example:
        // public ParameterSet SetIntensity(float intensity) { SetValue("bloomIntensity", intensity); return this; }
    }
}