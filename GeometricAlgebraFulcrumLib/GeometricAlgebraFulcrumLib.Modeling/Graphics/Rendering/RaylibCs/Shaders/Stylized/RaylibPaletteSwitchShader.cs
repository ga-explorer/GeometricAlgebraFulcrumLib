using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Stylized;

/// <summary>
/// A post-processing shader that actively clamps and maps the original colors of a scene to a specific,
/// predefined limited color palette.
/// </summary>
public sealed class RaylibPaletteSwitchShader : RaylibShader
{
    public const string VertexShader = "";
    
    public const string FragmentShader = @"
#version 330

const int MAX_INDEXED_COLORS = 8;

// Input fragment attributes (from fragment shader)
in vec2 fragTexCoord;
in vec4 fragColor;

// Input uniform values
uniform sampler2D texture0;
uniform ivec3 palette[MAX_INDEXED_COLORS];
//uniform sampler2D palette; // Alternative to ivec3, palette provided as a 256x1 texture

// Output fragment color
out vec4 finalColor;

void main()
{
    // Texel color fetching from texture sampler
    // NOTE: The texel is actually the GRAYSCALE index color
    vec4 texelColor = texture(texture0, fragTexCoord)*fragColor;

    // Convert the (normalized) texel color RED component (GB would work, too)
    // to the palette index by scaling up from [0..1] to [0..255]
    int index = int(texelColor.r*255.0);
    ivec3 color = palette[index];

    //finalColor = texture(palette, texelColor.xy); // Alternative to ivec3

    // Calculate final fragment color. Note that the palette color components
    // are defined in the range [0..255] and need to be normalized to [0..1]
    finalColor = vec4(color/255.0, texelColor.a);
}";

    
    public RaylibPaletteSwitchShader() : base(VertexShader, FragmentShader)
    {
        // Pre-cache uniform location
        GetUniformLocation("palette");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// CPU-side parameter set for the PaletteSwitch shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibPaletteSwitchShader shader)
            : base(shader)
        {
        }

        /// <summary>
        /// Sets the palette as an array of integer RGB triples (each three ints represent one colour).
        /// The shader expects an array of ivec3.
        /// </summary>
        public ParameterSet SetPalette(int[] palette)
        {
            int location = BaseShader.GetUniformLocation("palette");
            unsafe
            {
                fixed (int* ptr = palette)
                {
                    Raylib.SetShaderValueV(
                        BaseShader.Shader,
                        location,
                        ptr,
                        ShaderUniformDataType.IVec3,
                        palette.Length
                    );
                }
            }
            return this;
        }
    }
}