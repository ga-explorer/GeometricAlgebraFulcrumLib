using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// A utility shader that blends a texture with the base screen output or another texture using
/// a configurable dividing threshold or blend factor.
/// </summary>
public sealed class RaylibColorMixShader : RaylibShader
{
    public const string VertexShader = "";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec3 vertexPos;
in vec2 fragTexCoord;
in vec4 fragColor;

// Input uniform values
uniform sampler2D texture0;
uniform sampler2D texture1;
uniform vec4 colDiffuse;

uniform float divider = 0.5;

out vec4 finalColor;

void main()
{
    // Texel color fetching from texture sampler
    vec4 texelColor0 = texture(texture0, fragTexCoord);
    vec4 texelColor1 = texture(texture1, fragTexCoord);

    float x = fract(fragTexCoord.s);
    float final = smoothstep(divider - 0.1, divider + 0.1, x);

    finalColor = mix(texelColor0, texelColor1, final);
}
";

    
    public RaylibColorMixShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("texture1");
        GetUniformLocation("divider");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the ColorMix shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibColorMixShader shader) : base(shader) { }

        /// <summary>
        /// Binds the first texture to blend with the screen.
        /// </summary>
        public ParameterSet SetTexture1(Texture2D texture)
        {
            SetTexture("texture1", texture);
            return this;
        }

        /// <summary>
        /// Sets the divider (blend threshold) value.
        /// </summary>
        public ParameterSet SetDivider(float divider)
        {
            SetValue("divider", divider);
            return this;
        }
    }
}