namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.ScreenEffects;

/// <summary>
/// A post-processing shader that intentionally lowers the effective resolution of the rendering,
/// creating a chunky, mosaic-like pixelated retro aesthetic.
/// </summary>
public sealed class RaylibPixelizerShader : RaylibShader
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

// NOTE: Render size values must be passed from code
const float renderWidth = 800;
const float renderHeight = 450;

uniform float pixelWidth = 5.0;
uniform float pixelHeight = 5.0;

void main()
{
    float dx = pixelWidth*(1.0/renderWidth);
    float dy = pixelHeight*(1.0/renderHeight);

    vec2 coord = vec2(dx*floor(fragTexCoord.x/dx), dy*floor(fragTexCoord.y/dy));

    vec3 tc = texture(texture0, coord).rgb;

    finalColor = vec4(tc, 1.0);
}
";

    
    public RaylibPixelizerShader() : base(VertexShader, FragmentShader)
    {
        // Pre-cache uniform locations
        GetUniformLocation("pixelWidth");
        GetUniformLocation("pixelHeight");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// CPU-side parameter set for the Pixelizer shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibPixelizerShader shader)
            : base(shader)
        {
        }

        /// <summary>
        /// Sets the width of each pixel block.
        /// </summary>
        public ParameterSet SetPixelWidth(float pixelWidth)
        {
            SetValue("pixelWidth", pixelWidth);
            return this;
        }

        /// <summary>
        /// Sets the height of each pixel block.
        /// </summary>
        public ParameterSet SetPixelHeight(float pixelHeight)
        {
            SetValue("pixelHeight", pixelHeight);
            return this;
        }
    }
}