using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// A 2D masking shader that renders up to three interactive, localized circular light sources,
/// fading the surrounding unlit areas into darkness.
/// </summary>
public sealed class RaylibSpotlightShader : RaylibShader
{
    public const string VertexShader = "";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;
in vec4 fragColor;

// Output fragment color
out vec4 finalColor;

// NOTE: Add your custom variables here

#define MAX_SPOTS   3

struct Spot {
    vec2 pos;        // window coords of spot
    float inner;    // inner fully transparent centre radius
    float radius;    // alpha fades out to this radius
};

uniform Spot spots[MAX_SPOTS];      // Spotlight positions array
uniform float screenWidth;          // Width of the screen

void main()
{
    float alpha = 1.0;

    // Get the position of the current fragment (screen coordinates!)
    vec2 pos = vec2(gl_FragCoord.x, gl_FragCoord.y);

    // Find out which spotlight is nearest
    float d = 65000;  // some high value
    int fi = -1;      // found index

    for (int i = 0; i < MAX_SPOTS; i++)
    {
        for (int j = 0; j < MAX_SPOTS; j++)
        {
            float dj = distance(pos, spots[j].pos) - spots[j].radius + spots[i].radius;

            if (d > dj)
            {
                d = dj;
                fi = i;
            }
        }
    }

    // d now equals distance to nearest spot...
    // allowing for the different radii of all spotlights
    if (fi != -1)
    {
        if (d > spots[fi].radius) alpha = 1.0;
        else
        {
            if (d < spots[fi].inner) alpha = 0.0;
            else alpha = (d - spots[fi].inner)/(spots[fi].radius - spots[fi].inner);
        }
    }

    // Right hand side of screen is dimly lit,
    // could make the threshold value user definable
    if ((pos.x > screenWidth/2.0) && (alpha > 0.9)) alpha = 0.9;

    finalColor = vec4(0, 0, 0, alpha);
}
";

    
    public RaylibSpotlightShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("screenWidth");
        for (int i = 0; i < 3; i++)
        {
            GetUniformLocation($"spots[{i}].pos");
            GetUniformLocation($"spots[{i}].inner");
            GetUniformLocation($"spots[{i}].radius");
        }
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Spotlight shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibSpotlightShader shader) : base(shader) { }

        /// <summary>
        /// Sets the screen width (in pixels) used to correct aspect ratio for circular spots.
        /// </summary>
        public ParameterSet SetScreenWidth(float screenWidth)
        {
            SetValue("screenWidth", screenWidth);
            return this;
        }

        /// <summary>
        /// Configures one of up to three spotlight sources.
        /// </summary>
        /// <param name="index">Spot index (0–2).</param>
        /// <param name="position">Position in screen coordinates (normalized 0–1).</param>
        /// <param name="innerRadius">Radius of the fully lit inner circle.</param>
        /// <param name="outerRadius">Radius of the falloff outer circle.</param>
        public ParameterSet SetSpot(int index, Vector2 position, float innerRadius, float outerRadius)
        {
            if (index < 0 || index >= 3) return this;
            SetValue($"spots[{index}].pos", position);
            SetValue($"spots[{index}].inner", innerRadius);
            SetValue($"spots[{index}].radius", outerRadius);
            return this;
        }
    }
}