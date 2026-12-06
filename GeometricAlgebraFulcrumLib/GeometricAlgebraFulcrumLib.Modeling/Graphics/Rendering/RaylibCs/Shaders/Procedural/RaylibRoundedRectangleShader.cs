using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Procedural;

/// <summary>
/// A procedural 2D UI shader that draws mathematically perfect rounded rectangles with configurable
/// borders and drop shadows using Signed Distance Fields.
/// </summary>
public sealed class RaylibRoundedRectangleShader : RaylibShader
{
    public const string VertexShader = "";
    
    public const string FragmentShader = @"
// Note: SDF by Iñigo Quilez is licensed under MIT License

#version 330

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;
in vec4 fragColor;

// Input uniform values
uniform sampler2D texture0;
uniform vec4 colDiffuse;

// Output fragment color
out vec4 finalColor;

uniform vec4 rectangle; // Rectangle dimensions (x, y, width, height)
uniform vec4 radius; // Corner radius (top-left, top-right, bottom-left, bottom-right)
uniform vec4 color;

// Shadow parameters
uniform float shadowRadius;
uniform vec2 shadowOffset;
uniform float shadowScale;
uniform vec4 shadowColor;

// Border parameters
uniform float borderThickness;
uniform vec4 borderColor;

// Create a rounded rectangle using signed distance field
// Thanks to Iñigo Quilez (https://www.iquilezles.org/www/articles/distfunctions/distfunctions.htm)
// And thanks to inobelar (https://www.shadertoy.com/view/fsdyzB) for shader
// MIT License
float RoundedRectangleSDF(vec2 fragCoord, vec2 center, vec2 halfSize, vec4 radius)
{
    vec2 fragFromCenter = fragCoord - center;

    // Determine which corner radius to use
    radius.xy = (fragFromCenter.y > 0.0) ? radius.xy : radius.zw;
    radius.x  = (fragFromCenter.x < 0.0) ? radius.x  : radius.y;

    // Calculate signed distance field
    vec2 dist = abs(fragFromCenter) - halfSize + radius.x;
    return min(max(dist.x, dist.y), 0.0) + length(max(dist, 0.0)) - radius.x;
}

void main()
{
    // Texel color fetching from texture sampler
    vec4 texelColor = texture(texture0, fragTexCoord);

    // Requires fragment coordinate in pixels
    vec2 fragCoord = gl_FragCoord.xy;

    // Calculate signed distance field for rounded rectangle
    vec2 halfSize = rectangle.zw*0.5;
    vec2 center = rectangle.xy + halfSize;
    float recSDF = RoundedRectangleSDF(fragCoord, center, halfSize, radius);

    // Calculate signed distance field for rectangle shadow
    vec2 shadowHalfSize = halfSize*shadowScale;
    vec2 shadowCenter = center + shadowOffset;
    float shadowSDF = RoundedRectangleSDF(fragCoord, shadowCenter, shadowHalfSize, radius);

    // Caculate alpha factors
    float recFactor = smoothstep(1.0, 0.0, recSDF);
    float shadowFactor = smoothstep(shadowRadius, 0.0, shadowSDF);
    float borderFactor = smoothstep(0.0, 1.0, recSDF + borderThickness)*recFactor;

    // Multiply each color by its respective alpha factor
    vec4 recColor = vec4(color.rgb, color.a*recFactor);
    vec4 shadowCol = vec4(shadowColor.rgb, shadowColor.a*shadowFactor);
    vec4 borderCol = vec4(borderColor.rgb, borderColor.a*borderFactor);

    // Combine the colors in the order (shadow, rectangle, border)
    finalColor = mix(mix(shadowCol, recColor, recColor.a), borderCol, borderCol.a);
}
";

    
    public RaylibRoundedRectangleShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache all uniform locations
        GetUniformLocation("rectangle");
        GetUniformLocation("radius");
        GetUniformLocation("color");
        GetUniformLocation("shadowRadius");
        GetUniformLocation("shadowOffset");
        GetUniformLocation("shadowScale");
        GetUniformLocation("shadowColor");
        GetUniformLocation("borderThickness");
        GetUniformLocation("borderColor");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the RoundedRectangle shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibRoundedRectangleShader shader) : base(shader) { }

        /// <summary>
        /// Sets the rectangle bounds (x, y, width, height) in screen coordinates.
        /// </summary>
        public ParameterSet SetRectangle(Vector4 rectangle)
        {
            SetValue("rectangle", rectangle);
            return this;
        }

        /// <summary>
        /// Sets the corner radii (top‑left, top‑right, bottom‑right, bottom‑left).
        /// </summary>
        public ParameterSet SetRadius(Vector4 radius)
        {
            SetValue("radius", radius);
            return this;
        }

        /// <summary>
        /// Sets the fill colour (RGBA).
        /// </summary>
        public ParameterSet SetColor(Vector4 color)
        {
            SetValue("color", color);
            return this;
        }

        /// <summary>
        /// Sets the shadow blur radius.
        /// </summary>
        public ParameterSet SetShadowRadius(float shadowRadius)
        {
            SetValue("shadowRadius", shadowRadius);
            return this;
        }

        /// <summary>
        /// Sets the shadow offset (x, y) relative to the rectangle.
        /// </summary>
        public ParameterSet SetShadowOffset(Vector2 shadowOffset)
        {
            SetValue("shadowOffset", shadowOffset);
            return this;
        }

        /// <summary>
        /// Sets the shadow scaling factor.
        /// </summary>
        public ParameterSet SetShadowScale(float shadowScale)
        {
            SetValue("shadowScale", shadowScale);
            return this;
        }

        /// <summary>
        /// Sets the shadow colour (RGBA).
        /// </summary>
        public ParameterSet SetShadowColor(Vector4 shadowColor)
        {
            SetValue("shadowColor", shadowColor);
            return this;
        }

        /// <summary>
        /// Sets the border thickness in pixels.
        /// </summary>
        public ParameterSet SetBorderThickness(float borderThickness)
        {
            SetValue("borderThickness", borderThickness);
            return this;
        }

        /// <summary>
        /// Sets the border colour (RGBA).
        /// </summary>
        public ParameterSet SetBorderColor(Vector4 borderColor)
        {
            SetValue("borderColor", borderColor);
            return this;
        }
    }
}