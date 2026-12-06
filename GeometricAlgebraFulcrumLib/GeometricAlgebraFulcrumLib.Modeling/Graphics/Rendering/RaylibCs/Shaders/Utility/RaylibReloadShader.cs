using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// A live‑coding utility shader designed to be dynamically reloaded from disk at runtime while
/// tracking ongoing screen resolution, mouse, and time data.
/// </summary>
public sealed class RaylibReloadShader : RaylibShader
{
    public const string VertexShader = "";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;           // Texture coordinates (sampler2D)
in vec4 fragColor;              // Tint color

// Output fragment color
out vec4 finalColor;            // Output fragment color

// Uniform inputs
uniform vec2 resolution;        // Viewport resolution (in pixels)
uniform vec2 mouse;             // Mouse pixel xy coordinates
uniform float time;             // Total run time (in secods)

// Draw circle
vec4 DrawCircle(vec2 fragCoord, vec2 position, float radius, vec3 color)
{
    float d = length(position - fragCoord) - radius;
    float t = clamp(d, 0.0, 1.0);
    return vec4(color, 1.0 - t);
}

void main()
{
    vec2 fragCoord = gl_FragCoord.xy;
    vec2 position = vec2(mouse.x, resolution.y - mouse.y);
    float radius = 40.0;

    // Draw background layer
    vec4 colorA = vec4(0.2,0.2,0.8, 1.0);
    vec4 colorB = vec4(1.0,0.7,0.2, 1.0);
    vec4 layer1 = mix(colorA, colorB, abs(sin(time*0.1)));

    // Draw circle layer
    vec3 color = vec3(0.9, 0.16, 0.21);
    vec4 layer2 = DrawCircle(fragCoord, position, radius, color);

    // Blend the two layers
    finalColor = mix(layer1, layer2, layer2.a);
}
";

    
    public RaylibReloadShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("resolution");
        GetUniformLocation("mouse");
        GetUniformLocation("time");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Reload shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibReloadShader shader) : base(shader) { }

        /// <summary>
        /// Sets the screen resolution (width, height) for aspect‑correct rendering.
        /// </summary>
        public ParameterSet SetResolution(Vector2 resolution)
        {
            SetValue("resolution", resolution);
            return this;
        }

        /// <summary>
        /// Sets the mouse position (normalised to 0–1 or pixel coordinates).
        /// </summary>
        public ParameterSet SetMouse(Vector2 mouse)
        {
            SetValue("mouse", mouse);
            return this;
        }

        /// <summary>
        /// Sets the current time in seconds (used for animated effects).
        /// </summary>
        public ParameterSet SetTime(float time)
        {
            SetValue("time", time);
            return this;
        }
    }
}