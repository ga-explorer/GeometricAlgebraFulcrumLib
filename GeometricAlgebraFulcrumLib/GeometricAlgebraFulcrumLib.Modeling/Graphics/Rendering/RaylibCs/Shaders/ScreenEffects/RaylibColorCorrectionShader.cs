namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.ScreenEffects;

/// <summary>
/// A post-processing shader that allows for fine-tuning the contrast, saturation, and brightness
/// of the final rendered image.
/// </summary>
public sealed class RaylibColorCorrectionShader : RaylibShader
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

uniform float contrast;
uniform float saturation;
uniform float brightness;

// Output fragment color
out vec4 finalColor;

void main()
{
    vec4 texel = texture(texture0, fragTexCoord);   // Get texel color

    // Apply contrast
    texel.rgb = (texel.rgb - 0.5f)*(contrast/100.0f + 1.0f) + 0.5f;

    // Apply brightness
    texel.rgb = texel.rgb + brightness/100.0f;

    // Apply saturation
    float intensity = dot(texel.rgb, vec3(0.299f, 0.587f, 0.114f));
    texel.rgb = (texel.rgb - intensity)*saturation/100.0f + texel.rgb;

    // Output resulting color
    finalColor = texel;
}
";

    
    public RaylibColorCorrectionShader() : base(VertexShader, FragmentShader)
    {
        // Pre-cache uniform locations
        GetUniformLocation("contrast");
        GetUniformLocation("saturation");
        GetUniformLocation("brightness");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// CPU-side parameter set for the Color Correction shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibColorCorrectionShader shader)
            : base(shader)
        {
        }

        /// <summary>
        /// Sets the contrast multiplier (typical range 0.0 – 2.0, 1.0 = no change).
        /// </summary>
        public ParameterSet SetContrast(float contrast)
        {
            SetValue("contrast", contrast);
            return this;
        }

        /// <summary>
        /// Sets the saturation multiplier (typical range 0.0 – 2.0, 1.0 = no change).
        /// </summary>
        public ParameterSet SetSaturation(float saturation)
        {
            SetValue("saturation", saturation);
            return this;
        }

        /// <summary>
        /// Sets the brightness multiplier (typical range 0.0 – 2.0, 1.0 = no change).
        /// </summary>
        public ParameterSet SetBrightness(float brightness)
        {
            SetValue("brightness", brightness);
            return this;
        }
    }
}