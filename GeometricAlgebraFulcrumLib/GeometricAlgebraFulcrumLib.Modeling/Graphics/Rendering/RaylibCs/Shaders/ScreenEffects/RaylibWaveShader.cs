using System.Numerics;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.ScreenEffects;

/// <summary>
/// A geometric and UV displacement shader that utilizes sine waves over time to simulate a rippling,
/// liquid-like, or waving flag effect.
/// </summary>
public sealed class RaylibWaveShader : RaylibShader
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

uniform float seconds;

uniform vec2 size;

uniform float freqX;
uniform float freqY;
uniform float ampX;
uniform float ampY;
uniform float speedX;
uniform float speedY;

void main()
{
    float pixelWidth = 1.0/size.x;
    float pixelHeight = 1.0/size.y;
    float aspect = pixelHeight/pixelWidth;
    float boxLeft = 0.0;
    float boxTop = 0.0;

    vec2 p = fragTexCoord;
    p.x += cos((fragTexCoord.y - boxTop)*freqX/(pixelWidth*750.0) + (seconds*speedX))*ampX*pixelWidth;
    p.y += sin((fragTexCoord.x - boxLeft)*freqY*aspect/(pixelHeight*750.0) + (seconds*speedY))*ampY*pixelHeight;

    finalColor = texture(texture0, p)*colDiffuse*fragColor;
}
";

    
    public RaylibWaveShader() : base(VertexShader, FragmentShader)
    {
        // Pre-cache locations
        GetUniformLocation("seconds");
        GetUniformLocation("size");
        GetUniformLocation("freqX");
        GetUniformLocation("freqY");
        GetUniformLocation("ampX");
        GetUniformLocation("ampY");
        GetUniformLocation("speedX");
        GetUniformLocation("speedY");
    }
    
    public ParameterSet CreateParameterSet()
    {
        return new ParameterSet(this);
    }
    
    /// <summary>
    /// The CPU-side Material Instance for the Wave Shader.
    /// </summary>
    public sealed class ParameterSet(RaylibWaveShader baseShader) : 
        RaylibShaderParameterSet(baseShader)
    {
        public ParameterSet SetSeconds(float s)
        {
            SetValue("seconds", s);
            return this;
        }

        public ParameterSet SetSize(Vector2 sz)
        {
            SetValue("size", sz);
            return this;
        }

        public ParameterSet SetFreqX(float freq)
        {
            SetValue("freqX", freq);
            return this;
        }

        public ParameterSet SetFreqY(float freq)
        {
            SetValue("freqY", freq);
            return this;
        }

        public ParameterSet SetAmpX(float amp)
        {
            SetValue("ampX", amp);
            return this;
        }

        public ParameterSet SetAmpY(float amp)
        {
            SetValue("ampY", amp);
            return this;
        }

        public ParameterSet SetSpeedX(float speed)
        {
            SetValue("speedX", speed);
            return this;
        }

        public ParameterSet SetSpeedY(float speed)
        {
            SetValue("speedY", speed);
            return this;
        }
    }
}

