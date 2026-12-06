namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// A rendering shader designed to combine standard rasterization pipelines with custom
/// screen-space techniques or ray-traced elements.
/// </summary>
public class RaylibHybridRasterShader() : RaylibShader(VertexShader, FragmentShader)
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
    vec4 texelColor = texture(texture0, fragTexCoord);

    finalColor = texelColor*colDiffuse*fragColor;
    gl_FragDepth = finalColor.z;
}";

    
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// A parameterless material instance for the HybridRasterShader.
    /// </summary>
    public class ParameterSet(RaylibHybridRasterShader baseShader) : 
        RaylibShaderParameterSet(baseShader)
    {
        // No parameters to set, but ready for future expansion
    }
}