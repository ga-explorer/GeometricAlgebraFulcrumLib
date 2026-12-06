using System.Numerics;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Shaders.Lighting;

/// <summary>
/// A 3D lighting shader that enhances surface detail by perturbing geometry normals using a
/// tangent‑space normal map alongside per‑pixel lighting.
/// </summary>
public sealed class RaylibNormalmapShader : RaylibShader
{
    public const string VertexShader = @"
#version 330

in mat4 instanceTransform;

in vec3 vertexPosition;
in vec2 vertexTexCoord;
in vec3 vertexNormal;
in vec4 vertexTangent;
in vec4 vertexColor;

uniform mat4 mvp;

out vec3 fragPosition;
out vec2 fragTexCoord;
out vec4 fragColor;
out vec3 fragNormal;
out mat3 TBN;

void main()
{
    vec4 instColor = vec4(instanceTransform[0].w, instanceTransform[1].w, instanceTransform[2].w, instanceTransform[3].w);
    mat4 realTransform = mat4(
        vec4(instanceTransform[0].xyz, 0.0),
        vec4(instanceTransform[1].xyz, 0.0),
        vec4(instanceTransform[2].xyz, 0.0),
        vec4(instanceTransform[3].xyz, 1.0)
    );

    mat4 mvpi = mvp * realTransform;
    mat3 normalMatrix = transpose(inverse(mat3(realTransform)));

    fragPosition = vec3(realTransform * vec4(vertexPosition, 1.0));
    fragTexCoord = vertexTexCoord;
    fragColor = vertexColor * instColor;

    vec3 vertexBinormal = cross(vertexNormal, vertexTangent.xyz) * vertexTangent.w;
    fragNormal = normalize(normalMatrix * vertexNormal);
    
    vec3 fragTangent = normalize(normalMatrix * vertexTangent.xyz);
    fragTangent = normalize(fragTangent - dot(fragTangent, fragNormal) * fragNormal);
    vec3 fragBinormal = normalize(normalMatrix * vertexBinormal);
    fragBinormal = cross(fragNormal, fragTangent);

    TBN = transpose(mat3(fragTangent, fragBinormal, fragNormal));

    gl_Position = mvpi * vec4(vertexPosition, 1.0);
}
";
    
    public const string FragmentShader = @"
#version 330

// Input vertex attributes (from vertex shader)
in vec3 fragPosition;
in vec2 fragTexCoord;
in vec3 fragNormal; //used for when normal mapping is toggled off
in vec4 fragColor;

// Input uniform values
uniform sampler2D texture0;
uniform sampler2D normalMap;
uniform vec4 colDiffuse;

uniform vec3 viewPos;
uniform vec4 tintColor;

uniform vec3 lightPos;
uniform bool useNormalMap;
uniform float specularExponent;

// Output fragment color
out vec4 finalColor;

in mat3 TBN;

void main()
{
    vec4 texelColor = texture(texture0, vec2(fragTexCoord.x, fragTexCoord.y));
    vec3 specular = vec3(0.0);
    vec3 viewDir = normalize(viewPos - fragPosition);
    vec3 lightDir = normalize(lightPos - fragPosition);

    vec3 normal;
    if (useNormalMap)
    {
        normal = texture(normalMap, vec2(fragTexCoord.x, fragTexCoord.y)).rgb;

        //Transform normal values to the range -1.0 ... 1.0
        normal = normalize(normal*2.0 - 1.0);

        //Transform the normal from tangent-space to world-space for lighting calculation
        normal = normalize(normal*TBN);
    }
    else
    {
        normal = normalize(fragNormal);
    }

    vec4 tint = colDiffuse*fragColor;

    vec3 lightColor = vec3(1.0, 1.0, 1.0);
    float NdotL = max(dot(normal, lightDir), 0.0);
    vec3 lightDot = lightColor*NdotL;

    float specCo = 0.0;

    if (NdotL > 0.0) specCo = pow(max(0.0, dot(viewDir, reflect(-lightDir, normal))), specularExponent);

    specular += specCo;

    finalColor = (texelColor*((tint + vec4(specular, 1.0))*vec4(lightDot, 1.0)));
    finalColor += texelColor*(vec4(1.0, 1.0, 1.0, 1.0)/40.0)*tint;

    // Gamma correction
    finalColor = pow(finalColor, vec4(1.0/2.2));
    //finalColor = vec4(normal, 1.0);
}
";

    
    public RaylibNormalmapShader() : base(VertexShader, FragmentShader)
    {
        // Pre‑cache uniform locations
        GetUniformLocation("normalMap");
        GetUniformLocation("viewPos");
        GetUniformLocation("tintColor");
        GetUniformLocation("lightPos");
        GetUniformLocation("useNormalMap");
        GetUniformLocation("specularExponent");
    }

    /// <summary>
    /// Creates a new parameter set (material instance) for this shader.
    /// </summary>
    public ParameterSet CreateParameterSet() => new ParameterSet(this);

    /// <summary>
    /// CPU‑side parameter set for the Normalmap shader.
    /// </summary>
    public sealed class ParameterSet : RaylibShaderParameterSet
    {
        internal ParameterSet(RaylibNormalmapShader shader) : base(shader) { }

        /// <summary>
        /// Binds the tangent‑space normal map texture.
        /// </summary>
        public ParameterSet SetNormalMap(Texture2D texture)
        {
            SetTexture("normalMap", texture);
            return this;
        }

        /// <summary>
        /// Sets the camera/view position for specular calculations.
        /// </summary>
        public ParameterSet SetViewPos(Vector3 viewPos)
        {
            SetValue("viewPos", viewPos);
            return this;
        }

        /// <summary>
        /// Sets the base tint colour (multiplied with the final lighting).
        /// </summary>
        public ParameterSet SetTintColor(Vector4 tintColor)
        {
            SetValue("tintColor", tintColor);
            return this;
        }

        /// <summary>
        /// Sets the position of the main directional/point light.
        /// </summary>
        public ParameterSet SetLightPos(Vector3 lightPos)
        {
            SetValue("lightPos", lightPos);
            return this;
        }

        /// <summary>
        /// Toggles the use of the normal map (1 = enabled, 0 = disabled).
        /// </summary>
        public ParameterSet SetUseNormalMap(bool use)
        {
            SetValue("useNormalMap", use ? 1 : 0);
            return this;
        }

        /// <summary>
        /// Sets the specular exponent (shininess).
        /// </summary>
        public ParameterSet SetSpecularExponent(float exponent)
        {
            SetValue("specularExponent", exponent);
            return this;
        }
    }
}