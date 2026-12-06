using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// A 2D composition shader that uses a secondary texture to mask or cut out portions of the primary
/// rendering based on alpha or luminance.
/// </summary>
public sealed class RaylibMaskShader : RaylibShader
{
    public const string VertexShader = "";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;
in vec4 fragColor;

// Input uniform values
uniform sampler2D texture0;
uniform sampler2D mask;
uniform int frame;

// Output fragment color
out vec4 finalColor;

void main()
{
    vec4 maskColour = texture(mask, fragTexCoord + vec2(sin(-frame/150.0)/10.0, cos(-frame/170.0)/10.0));
    if (maskColour.r < 0.25) discard;
    vec4 texelColor = texture(texture0, fragTexCoord + vec2(sin(frame/90.0)/8.0, cos(frame/60.0)/8.0));

    finalColor = texelColor*maskColour;
}
";

    
    public RaylibMaskShader() : base(VertexShader, FragmentShader)
    {
        // Pre-cache locations
        GetUniformLocation("mask");
        GetUniformLocation("frame");
    }
    
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// The CPU-side Material Instance for the Mask Shader.
    /// </summary>
    public sealed class ParameterSet(RaylibMaskShader baseShader) : 
        RaylibShaderParameterSet(baseShader)
    {
        public ParameterSet SetMaskTexture(Texture2D tex)
        {
            SetTexture("mask", tex);
            return this;
        }

        public ParameterSet SetFrame(int frame)
        {
            SetValue("frame", frame);
            return this;
        }
    }
}