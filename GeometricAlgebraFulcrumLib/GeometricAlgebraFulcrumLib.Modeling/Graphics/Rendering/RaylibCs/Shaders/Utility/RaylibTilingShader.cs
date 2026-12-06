using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Utility;

/// <summary>
/// A UV-manipulation shader that repeats and wraps a given texture across the geometry based on a
/// custom, adjustable 2D tiling factor.
/// </summary>
public sealed class RaylibTilingShader : RaylibShader
{
    public const string VertexShader = "";
    
    public const string FragmentShader = @"
#version 330 core

// Input vertex attributes (from vertex shader)
in vec2 fragTexCoord;
in vec4 fragColor;

// Input uniform values
uniform sampler2D texture0;
uniform vec4 colDiffuse;

uniform vec2 tiling;

out vec4 finalColor;

void main()
{
    vec2 texCoord = fragTexCoord*tiling;

    finalColor = texture(texture0, texCoord)*colDiffuse;
}
";

    
    public RaylibTilingShader() : base(VertexShader, FragmentShader)
    {
        // Pre-cache locations
        GetUniformLocation("tiling");
    }
    
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }

    /// <summary>
    /// The CPU-side Material Instance for the Tiling Shader.
    /// </summary>
    public sealed class ParameterSet(RaylibTilingShader baseShader) : 
        RaylibShaderParameterSet(baseShader)
    {
        public ParameterSet SetTiling(Vector2 tiling)
        {
            SetValue("tiling", tiling);
            return this;
        }
    }
}
