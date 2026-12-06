using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// Visualizes depth data linearly on the screen, converting raw depth texture values into a
/// visible grayscale output with an optional Y‑axis flip.
/// </summary>
public sealed class RaylibDepthRenderShader : RaylibShader
{
    public const string VertexShader = "";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;

// Input uniform values
uniform sampler2D depthTexture;
uniform bool flipY;

const float nearPlane = 0.1;
const float farPlane = 100.0;

// Output fragment color
out vec4 finalColor;

void main()
{
    // Handle potential Y-flipping
    vec2 texCoord = fragTexCoord;
    if (flipY) texCoord.y = 1.0 - texCoord.y;

    // Sample depth
    float depth = texture(depthTexture, texCoord).r;

    // Linearize depth value
    float linearDepth = (2.0*nearPlane)/(farPlane + nearPlane - depth*(farPlane - nearPlane));

    // Output final color
    finalColor = vec4(vec3(linearDepth), 1.0);
}
";

    
    public RaylibDepthRenderShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("depthTexture");
        GetUniformLocation("flipY");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the DepthRender shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibDepthRenderShader shader) : base(shader) { }

        /// <summary>
        /// Binds the depth texture to visualise.
        /// </summary>
        public ParameterSet SetDepthTexture(Texture2D texture)
        {
            SetTexture("depthTexture", texture);
            return this;
        }

        /// <summary>
        /// Flips the Y‑axis of the output (useful for OpenGL vs DirectX conventions).
        /// </summary>
        public ParameterSet SetFlipY(bool flip)
        {
            SetValue("flipY", flip ? 1 : 0);
            return this;
        }
    }
}