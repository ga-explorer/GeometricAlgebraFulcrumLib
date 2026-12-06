namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// A geometry shader commonly used in multi‑pass rendering to generate a solid, slightly
/// expanded background hull for creating thick outlines.
/// </summary>
public sealed class RaylibOutlineHullShader() : 
    RaylibShader(VertexShader, FragmentShader)
{
    public const string VertexShader = @"
#version 330

in vec3 vertexPosition;
in vec3 vertexNormal;
in vec2 vertexTexCoord;
in vec4 vertexColor;

uniform mat4 mvp;
uniform float outlineThickness;

void main() {
    // Extrude vertex along its normal to create the hull.
    vec3 extruded = vertexPosition + vertexNormal * outlineThickness;
    gl_Position = mvp * vec4(extruded, 1.0);
}
";
    
    public const string FragmentShader = @"
#version 330

out vec4 finalColor;

void main() {
    finalColor = vec4(0.05, 0.05, 0.05, 1.0);
}";

    
    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the OutlineHull shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibOutlineHullShader shader) : base(shader) { }

        // No configurable parameters.
    }
}