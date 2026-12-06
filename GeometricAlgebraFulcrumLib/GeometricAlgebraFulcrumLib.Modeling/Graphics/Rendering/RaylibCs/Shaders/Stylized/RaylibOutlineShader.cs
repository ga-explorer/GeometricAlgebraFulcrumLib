using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Stylized;

/// <summary>
/// A 2D/post-processing shader that detects boundaries or texture alpha limits to draw a configurable, solid-colored outline around objects.
/// </summary>
public sealed class RaylibOutlineShader : RaylibShader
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

uniform vec2 textureSize;
uniform float outlineSize;
uniform vec4 outlineColor;

// Output fragment color
out vec4 finalColor;

void main()
{
    vec4 texel = texture(texture0, fragTexCoord);   // Get texel color
    vec2 texelScale = vec2(0.0);
    texelScale.x = outlineSize/textureSize.x;
    texelScale.y = outlineSize/textureSize.y;

    // We sample four corner texels, but only for the alpha channel (this is for the outline)
    vec4 corners = vec4(0.0);
    corners.x = texture(texture0, fragTexCoord + vec2(texelScale.x, texelScale.y)).a;
    corners.y = texture(texture0, fragTexCoord + vec2(texelScale.x, -texelScale.y)).a;
    corners.z = texture(texture0, fragTexCoord + vec2(-texelScale.x, texelScale.y)).a;
    corners.w = texture(texture0, fragTexCoord + vec2(-texelScale.x, -texelScale.y)).a;

    float outline = min(dot(corners, vec4(1.0)), 1.0);
    vec4 color = mix(vec4(0.0), outlineColor, outline);
    finalColor = mix(color, texel, texel.a);
}
";

    
    public RaylibOutlineShader() : base(VertexShader, FragmentShader)
    {
        // Pre-cache uniform locations
        GetUniformLocation("textureSize");
        GetUniformLocation("outlineSize");
        GetUniformLocation("outlineColor");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// CPU-side parameter set for the Outline shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibOutlineShader shader)
            : base(shader)
        {
        }

        /// <summary>
        /// Sets the size (width and height) of the input texture for proper edge detection.
        /// </summary>
        public ParameterSet SetTextureSize(Vector2 textureSize)
        {
            SetValue("textureSize", textureSize);
            return this;
        }

        /// <summary>
        /// Sets the thickness of the outline in pixels.
        /// </summary>
        public ParameterSet SetOutlineSize(float outlineSize)
        {
            SetValue("outlineSize", outlineSize);
            return this;
        }

        /// <summary>
        /// Sets the color of the outline as a RGBA vector.
        /// </summary>
        public ParameterSet SetOutlineColor(Vector4 outlineColor)
        {
            SetValue("outlineColor", outlineColor);
            return this;
        }
    }
}