namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// A diagnostic shader that visualises rendering overdraw by accumulating additive colours where
/// multiple polygons overlap on screen.
/// </summary>
public sealed class RaylibOverdrawShader() : RaylibShader(VertexShader, FragmentShader)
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

void main()
{
    // To show overdraw, we just render all the fragments
    // with a solid color and some transparency

    // NOTE: This is not a postpro render,
    // it will only render all screen texture in a plain color

    finalColor = vec4(1.0, 0.0, 0.0, 0.2);
}
";

    
    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Overdraw shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibOverdrawShader shader) : base(shader) { }

        // No configurable parameters.
    }
}